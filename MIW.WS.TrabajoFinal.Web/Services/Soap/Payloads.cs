using System.Runtime.Serialization;

// Copia de los contratos de datos de MIW.WS.TrabajoFinal.Auth (Payloads/Payloads.cs).
// Nombres, namespace y orden de los DataMember deben coincidir con los del servicio.
namespace MIW.WS.TrabajoFinal.Web.Services.Soap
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
        [DataMember(Order = 5)] public DateTime CreatedAt { get; set; }
    }

    [DataContract(Namespace = SoapNamespace.Value)]
    public class ListUsersRequest
    {
        [DataMember(Order = 1)] public int Page { get; set; } = 1;
        [DataMember(Order = 2)] public int Limit { get; set; } = 20;
        /// <summary>Opcional: texto contenido en el nombre o el email.</summary>
        [DataMember(Order = 3)] public string? Search { get; set; }
        /// <summary>Opcional: User o Admin.</summary>
        [DataMember(Order = 4)] public string? Role { get; set; }
    }

    [DataContract(Namespace = SoapNamespace.Value)]
    public class UserPage
    {
        [DataMember(Order = 1)] public List<UserResponse> Items { get; set; } = new();
        [DataMember(Order = 2)] public int Page { get; set; }
        [DataMember(Order = 3)] public int Limit { get; set; }
        [DataMember(Order = 4)] public int TotalItems { get; set; }
        [DataMember(Order = 5)] public int TotalPages { get; set; }
    }

    [DataContract(Namespace = SoapNamespace.Value)]
    public class ChangeRoleRequest
    {
        [DataMember(IsRequired = true, Order = 1)] public long UserId { get; set; }
        /// <summary>User o Admin.</summary>
        [DataMember(IsRequired = true, Order = 2)] public string Role { get; set; } = string.Empty;
    }

    [DataContract(Namespace = SoapNamespace.Value)]
    public class DeleteUserRequest
    {
        [DataMember(IsRequired = true, Order = 1)] public long UserId { get; set; }
    }

    [DataContract(Namespace = SoapNamespace.Value)]
    public class OperationResult
    {
        [DataMember(Order = 1)] public bool Success { get; set; } = true;
        [DataMember(Order = 2)] public string Message { get; set; } = string.Empty;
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
