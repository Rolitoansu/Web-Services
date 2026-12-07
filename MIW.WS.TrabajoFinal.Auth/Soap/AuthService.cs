using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using CoreWCF;
using MIW.WS.TrabajoFinal.Auth.Data;
using MIW.WS.TrabajoFinal.Auth.Model;
using MIW.WS.TrabajoFinal.Auth.Payloads;
using MIW.WS.TrabajoFinal.Auth.Security;
using MIW.WS.TrabajoFinal.Auth.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MIW.WS.TrabajoFinal.Auth.Soap
{
    public class AuthService : IAuthService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly PasswordHasher<User> _passwordHasher = new();

        public AuthService(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        private HttpContext HttpContext => _httpContextAccessor.HttpContext!;

        // Cada operación usa el DataContext del scope de su propia petición HTTP.
        private DataContext Context => HttpContext.RequestServices.GetRequiredService<DataContext>();

        public async Task<UserResponse> RegisterAsync(RegisterRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Name) || !new EmailAddressAttribute().IsValid(request.Email))
                throw Fault("InvalidData", "El nombre y un email válido son obligatorios.");
            if (request.Password is null || request.Password.Length < 8)
                throw Fault("InvalidData", "La contraseña debe tener al menos 8 caracteres.");
            if (await Context.Users.AnyAsync(u => u.Email == request.Email))
                throw Fault("EmailAlreadyRegistered", "Ya existe un usuario con ese email.");

            var user = new User(request.Name.Trim(), request.Email.Trim(), string.Empty);
            user.Password = _passwordHasher.HashPassword(user, request.Password);
            Context.Users.Add(user);
            await Context.SaveChangesAsync();

            await LoggingService.LogInfo(HttpContext.Request, $"Usuario registrado: {user.Id}");
            return ToResponse(user);
        }

        public async Task<AuthToken> LoginAsync(LoginRequest request)
        {
            var user = await Context.Users.FirstOrDefaultAsync(u => u.Email == request.Email);

            bool validCredentials = user is not null &&
                _passwordHasher.VerifyHashedPassword(user, user.Password, request.Password) != PasswordVerificationResult.Failed;

            if (!validCredentials)
            {
                await LoggingService.LogWarning(HttpContext.Request, $"Login attempt failed for user: {request.Email}");
                throw Fault("InvalidCredentials", "Wrong credentials!");
            }

            await LoggingService.LogInfo(HttpContext.Request, $"Login correcto: {user!.Id}");
            return new AuthToken
            {
                AccessToken = JwtUtil.GenerateToken(user),
                ExpiresIn = (int)JwtUtil.ExpirationTime.TotalSeconds
            };
        }

        public async Task<TokenValidation> ValidateTokenAsync(ValidateTokenRequest request)
        {
            var user = await UsuarioDelTokenAsync(request.Token);
            if (user is null)
            {
                await LoggingService.LogWarning(HttpContext.Request, "Token validation failed");
                return new TokenValidation { IsValid = false };
            }

            // Nombre, email y rol se devuelven desde la BD (no desde el token): así un usuario
            // borrado pierde el acceso y un cambio de rol se aplica en la siguiente petición.
            return new TokenValidation
            {
                IsValid = true,
                Sub = user.Value.User.Id.ToString(),
                Name = user.Value.User.Name,
                Email = user.Value.User.Email,
                Role = user.Value.User.Role.ToString(),
                Expiration = user.Value.Expiration
            };
        }

        // ===================== Administración (solo Admin) =====================

        public async Task<UserPage> ListUsersAsync(ListUsersRequest request)
        {
            await RequireAdminAsync();
            if (request.Page < 1 || request.Limit < 1 || request.Limit > 100)
                throw Fault("InvalidData", "Page debe ser >= 1 y Limit estar entre 1 y 100.");

            var query = Context.Users.AsQueryable();
            if (!string.IsNullOrWhiteSpace(request.Search))
                query = query.Where(u => u.Name.Contains(request.Search) || u.Email.Contains(request.Search));
            if (!string.IsNullOrWhiteSpace(request.Role))
            {
                if (!Enum.TryParse<Role>(request.Role, ignoreCase: true, out var role))
                    throw Fault("InvalidData", "Role debe ser User o Admin.");
                query = query.Where(u => u.Role == role);
            }

            var total = await query.CountAsync();
            var users = await query.OrderBy(u => u.Email)
                .Skip((request.Page - 1) * request.Limit).Take(request.Limit).ToListAsync();

            return new UserPage
            {
                Items = users.Select(ToResponse).ToList(),
                Page = request.Page,
                Limit = request.Limit,
                TotalItems = total,
                TotalPages = (int)Math.Ceiling(total / (double)request.Limit)
            };
        }

        public async Task<UserResponse> ChangeRoleAsync(ChangeRoleRequest request)
        {
            var admin = await RequireAdminAsync();
            if (!Enum.TryParse<Role>(request.Role, ignoreCase: true, out var role))
                throw Fault("InvalidData", "Role debe ser User o Admin.");

            var user = await Context.Users.FindAsync(request.UserId) ?? throw Fault("UserNotFound", "El usuario no existe.");
            if (user.Id == admin.Id && role != Role.Admin)
                throw Fault("InvalidOperation", "Un administrador no puede quitarse a sí mismo el rol de admin.");

            user.Role = role;
            await Context.SaveChangesAsync();
            await LoggingService.LogWarning(HttpContext.Request, $"Rol del usuario {user.Id} cambiado a {role} por el admin {admin.Id}");
            return ToResponse(user);
        }

        public async Task<OperationResult> DeleteUserAsync(DeleteUserRequest request)
        {
            var admin = await RequireAdminAsync();
            var user = await Context.Users.FindAsync(request.UserId) ?? throw Fault("UserNotFound", "El usuario no existe.");
            if (user.Id == admin.Id)
                throw Fault("InvalidOperation", "Un administrador no puede eliminarse a sí mismo.");

            Context.Users.Remove(user);
            await Context.SaveChangesAsync();
            await LoggingService.LogWarning(HttpContext.Request, $"Usuario {user.Id} eliminado por el admin {admin.Id}");
            return new OperationResult { Message = $"Usuario {user.Id} eliminado." };
        }

        // ===================== Helpers =====================

        /// <summary>Usuario (de la BD) al que pertenece un token válido, o null.</summary>
        private async Task<(User User, DateTime Expiration)?> UsuarioDelTokenAsync(string? token)
        {
            if (string.IsNullOrWhiteSpace(token)) return null;
            var result = await JwtUtil.ValidateTokenAsync(token);
            if (!result.IsValid) return null;

            var claims = new ClaimsPrincipal(result.ClaimsIdentity);
            if (!long.TryParse(claims.FindFirst("sub")?.Value, out var id)) return null;
            var user = await Context.Users.FindAsync(id);
            if (user is null) return null;

            var expiration = DateTimeOffset.FromUnixTimeSeconds(long.Parse(claims.FindFirst("exp")!.Value)).UtcDateTime;
            return (user, expiration);
        }

        /// <summary>Exige la cabecera "Authorization: Bearer token" de un usuario con rol Admin.</summary>
        private async Task<User> RequireAdminAsync()
        {
            var header = HttpContext.Request.Headers.Authorization.ToString();
            var token = header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? header[7..].Trim() : null;

            var user = await UsuarioDelTokenAsync(token)
                       ?? throw Fault("Unauthenticated", "Se requiere un token válido (cabecera Authorization: Bearer).");
            if (user.User.Role != Role.Admin)
            {
                await LoggingService.LogWarning(HttpContext.Request, $"El usuario {user.User.Id} intentó una operación de administración");
                throw Fault("Forbidden", "Operación reservada a administradores.");
            }
            return user.User;
        }

        private static UserResponse ToResponse(User u) =>
            new() { Id = u.Id, Name = u.Name, Email = u.Email, Role = u.Role.ToString(), CreatedAt = u.CreatedAt };

        private static FaultException Fault(string code, string message) =>
            new(new FaultReason(message), new FaultCode(code, SoapNamespace.Value), null);
    }
}
