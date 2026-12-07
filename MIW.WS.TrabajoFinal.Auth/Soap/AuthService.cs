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
            var result = await JwtUtil.ValidateTokenAsync(request.Token ?? string.Empty);
            if (!result.IsValid)
            {
                await LoggingService.LogWarning(HttpContext.Request, "Token validation failed");
                return new TokenValidation { IsValid = false };
            }

            var user = new ClaimsPrincipal(result.ClaimsIdentity);
            return new TokenValidation
            {
                IsValid = true,
                Sub = user.FindFirst("sub")?.Value,
                Name = user.Identity?.Name,
                Email = user.FindFirst("email")?.Value,
                Role = user.FindFirst("role")?.Value,
                Expiration = DateTimeOffset.FromUnixTimeSeconds(long.Parse(user.FindFirst("exp")!.Value)).UtcDateTime
            };
        }

        private static UserResponse ToResponse(User u) =>
            new() { Id = u.Id, Name = u.Name, Email = u.Email, Role = u.Role.ToString() };

        private static FaultException Fault(string code, string message) =>
            new(new FaultReason(message), new FaultCode(code, SoapNamespace.Value), null);
    }
}
