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

        private readonly LoginAttempts _attempts;

        public AuthService(IHttpContextAccessor httpContextAccessor, LoginAttempts attempts)
        {
            _attempts = attempts;
            _httpContextAccessor = httpContextAccessor;
        }

        private HttpContext HttpContext => _httpContextAccessor.HttpContext!;

        private DataContext Context => HttpContext.RequestServices.GetRequiredService<DataContext>();

        public async Task<UserResponse> RegisterAsync(RegisterRequest request)
        {
            var name = request.Name?.Trim() ?? string.Empty;
            var email = request.Email?.Trim() ?? string.Empty;
            if (name.Length is < 2 or > 50 || email.Length > 256 || !new EmailAddressAttribute().IsValid(email))
                throw Fault("InvalidData", "El nombre (2-50 caracteres) y un email válido son obligatorios.");
            if (request.Password is null || request.Password.Length is < 8 or > 128)
                throw Fault("InvalidData", "La contraseña debe tener entre 8 y 128 caracteres.");
            if (await Context.Users.AnyAsync(u => u.Email == email))
                throw Fault("EmailAlreadyRegistered", "Ya existe un usuario con ese email.");

            var user = new User(name, email, string.Empty);
            user.Password = _passwordHasher.HashPassword(user, request.Password);
            Context.Users.Add(user);
            try
            {
                await Context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                throw Fault("EmailAlreadyRegistered", "Ya existe un usuario con ese email.");
            }

            await LoggingService.LogInfo(HttpContext.Request, $"Usuario registrado: {user.Id}");
            return ToResponse(user);
        }

        public async Task<AuthToken> LoginAsync(LoginRequest request)
        {
            var email = request.Email?.Trim() ?? string.Empty;
            if (_attempts.IsBlocked(email))
                throw Fault("TooManyAttempts", "Demasiados intentos fallidos. Espera unos minutos.");

            var user = await Context.Users.FirstOrDefaultAsync(u => u.Email == email);

            bool validCredentials = user is not null && request.Password is not null &&
                _passwordHasher.VerifyHashedPassword(user, user.Password, request.Password) != PasswordVerificationResult.Failed;

            if (!validCredentials)
            {
                _attempts.Fail(email);
                await LoggingService.LogWarning(HttpContext.Request, $"Login attempt failed for user: {email}");
                throw Fault("InvalidCredentials", "Wrong credentials!");
            }
            _attempts.Reset(email);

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
