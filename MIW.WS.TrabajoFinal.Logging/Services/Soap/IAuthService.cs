using System.Runtime.Serialization;
using System.ServiceModel;

namespace MIW.WS.TrabajoFinal.Logging.Services.Soap
{
    // Copia (parcial) del contrato SOAP de MIW.WS.TrabajoFinal.Auth.
    // El nombre del servicio, el namespace y los nombres de operaciones y tipos deben coincidir.

    public static class SoapNamespace
    {
        public const string Value = "http://miw.ws.trabajofinal/auth";
    }

    [ServiceContract(Namespace = SoapNamespace.Value, Name = "AuthService")]
    public interface IAuthService
    {
        [OperationContract(Name = "ValidateToken")]
        Task<TokenValidation> ValidateTokenAsync(ValidateTokenRequest request);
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
