using System.Security.Claims;
using Carburo.Auth.Security;
using Carburo.Auth.Services;
using Carburo.Shared.Security;
using CoreWCF;

namespace Carburo.Auth.Soap;

/// <summary>
/// Adaptador SOAP: traduce las operaciones del contrato a <see cref="AuthManager"/> y las
/// <see cref="AuthException"/> a SOAP Faults tipados. Las operaciones autenticadas leen el
/// JWT de la cabecera HTTP <c>Authorization: Bearer …</c>.
/// </summary>
public sealed class AuthSoapService(IHttpContextAccessor accessor, TokenService tokens, ILogger<AuthSoapService> logger)
    : IAuthService
{
    private HttpContext Http => accessor.HttpContext
                                ?? throw new InvalidOperationException("Sin HttpContext en la operación SOAP.");

    // Cada operación usa el scope de DI de su propia petición HTTP (DbContext incluido).
    private AuthManager Manager => Http.RequestServices.GetRequiredService<AuthManager>();
    private CancellationToken Ct => Http.RequestAborted;

    public Task<AuthResult> RegisterAsync(RegisterRequest request) =>
        Ejecutar(() => Manager.RegistrarAsync(request ?? new(), Ct));

    public Task<AuthResult> LoginAsync(LoginRequest request) =>
        Ejecutar(() => Manager.LoginAsync(request ?? new(), Ct));

    public Task<AuthResult> RefreshTokenAsync(RefreshTokenRequest request) =>
        Ejecutar(() => Manager.RefrescarAsync(request?.RefreshToken ?? "", Ct));

    public Task<OperationResult> LogoutAsync(RefreshTokenRequest request) =>
        Ejecutar(async () =>
        {
            await Manager.LogoutAsync(await LlamanteAsync(), request?.RefreshToken ?? "", Ct);
            return new OperationResult { Message = "Sesión cerrada." };
        });

    public Task<TokenValidation> ValidateTokenAsync(ValidateTokenRequest request) =>
        Ejecutar(() => Manager.ValidarTokenAsync(request?.AccessToken ?? ""));

    public Task<UserProfile> GetMyProfileAsync() =>
        Ejecutar(async () => await Manager.PerfilAsync(await LlamanteAsync(), Ct));

    public Task<OperationResult> ChangePasswordAsync(ChangePasswordRequest request) =>
        Ejecutar(async () =>
        {
            await Manager.CambiarPasswordAsync(await LlamanteAsync(), request ?? new(), Ct);
            return new OperationResult { Message = "Contraseña cambiada. Se han cerrado las demás sesiones." };
        });

    public Task<UserPage> ListUsersAsync(ListUsersRequest request) =>
        Ejecutar(async () =>
        {
            await LlamanteAsync(soloAdmin: true);
            return await Manager.ListarUsuariosAsync(request ?? new(), Ct);
        });

    public Task<UserProfile> ChangeRoleAsync(ChangeRoleRequest request) =>
        Ejecutar(async () => await Manager.CambiarRolAsync(await LlamanteAsync(soloAdmin: true), request ?? new(), Ct));

    public Task<UserProfile> SetUserActiveAsync(SetUserActiveRequest request) =>
        Ejecutar(async () => await Manager.CambiarActivoAsync(await LlamanteAsync(soloAdmin: true), request ?? new(), Ct));

    private async Task<ClaimsIdentity> LlamanteAsync(bool soloAdmin = false)
    {
        var cabecera = Http.Request.Headers.Authorization.ToString();
        var token = cabecera.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? cabecera[7..].Trim() : null;

        var identidad = await tokens.ValidarAsync(token) ?? throw AuthException.NoAutenticado();
        if (soloAdmin && !identidad.HasClaim(CarburoClaims.Role, CarburoRoles.Admin))
        {
            logger.LogWarning("Usuario {UserId} sin rol admin intentó una operación de administración",
                identidad.FindFirst(CarburoClaims.Subject)?.Value);
            throw AuthException.Prohibido();
        }
        return identidad;
    }

    private async Task<T> Ejecutar<T>(Func<Task<T>> operacion)
    {
        try
        {
            return await operacion();
        }
        catch (AuthException ex)
        {
            throw new FaultException<AuthFault>(
                new AuthFault { Code = ex.Code, Message = ex.Message },
                new FaultReason(ex.Message),
                FaultCode.CreateSenderFaultCode(ex.Code, Ns.Value),
                null);
        }
        catch (Exception ex) when (ex is not FaultException)
        {
            logger.LogError(ex, "Error inesperado en operación SOAP");
            throw new FaultException(new FaultReason("Error interno del servicio de autenticación."),
                FaultCode.CreateReceiverFaultCode("INTERNAL_ERROR", Ns.Value), null);
        }
    }
}
