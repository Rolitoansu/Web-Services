using System.Runtime.Serialization;

namespace MIW.WS.TrabajoFinal.Auth.Payloads
{
    /// <summary>Espacio de nombres XML del contrato SOAP. Los clientes deben usar el mismo.</summary>
    public static class SoapNamespace
    {
        public const string Value = "http://miw.ws.trabajofinal/auth";
    }

    [DataContract(Namespace = SoapNamespace.Value)]
    public class LoginRequest
    {
        [DataMember(IsRequired = true, Order = 1)] public string Email { get; set; } = string.Empty;
        [DataMember(IsRequired = true, Order = 2)] public string Password { get; set; } = string.Empty;
    }

    [DataContract(Namespace = SoapNamespace.Value)]
    public class AuthToken
    {
        [DataMember(Order = 1)] public string AccessToken { get; set; } = string.Empty;
        [DataMember(Order = 2)] public string TokenType { get; set; } = "Bearer";
        [DataMember(Order = 3)] public int ExpiresIn { get; set; }
    }

    [DataContract(Namespace = SoapNamespace.Value)]
    public class RegisterRequest
    {
        [DataMember(IsRequired = true, Order = 1)] public string Name { get; set; } = string.Empty;
        [DataMember(IsRequired = true, Order = 2)] public string Email { get; set; } = string.Empty;
        [DataMember(IsRequired = true, Order = 3)] public string Password { get; set; } = string.Empty;
    }

    [DataContract(Namespace = SoapNamespace.Value)]
    public class UserResponse
    {
        [DataMember(Order = 1)] public long Id { get; set; }
        [DataMember(Order = 2)] public string Name { get; set; } = string.Empty;
        [DataMember(Order = 3)] public string Email { get; set; } = string.Empty;
        [DataMember(Order = 4)] public string Role { get; set; } = string.Empty;
    }

    [DataContract(Namespace = SoapNamespace.Value)]
    public class ValidateTokenRequest
    {
        [DataMember(IsRequired = true, Order = 1)] public string Token { get; set; } = string.Empty;
    }

    [DataContract(Namespace = SoapNamespace.Value)]
    public class TokenValidation
    {
        [DataMember(Order = 1)] public bool IsValid { get; set; }
        [DataMember(Order = 2)] public string? Sub { get; set; }
        [DataMember(Order = 3)] public string? Name { get; set; }
        [DataMember(Order = 4)] public string? Email { get; set; }
        [DataMember(Order = 5)] public string? Role { get; set; }
        [DataMember(Order = 6)] public DateTime? Expiration { get; set; }
    }
}
