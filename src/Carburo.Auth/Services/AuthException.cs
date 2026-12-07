namespace Carburo.Auth.Services;

/// <summary>Error de negocio de autenticación; la capa SOAP lo convierte en un Fault tipado.</summary>
public sealed class AuthException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;

    public static AuthException Validacion(string message) => new("VALIDATION_ERROR", message);
    public static AuthException NoAutenticado() => new("UNAUTHENTICATED", "Se requiere un access token válido (cabecera Authorization: Bearer).");
    public static AuthException Prohibido() => new("FORBIDDEN", "Operación reservada a administradores.");
}
