using CoreWCF;
using MIW.WS.TrabajoFinal.Auth.Payloads;

namespace MIW.WS.TrabajoFinal.Auth.Soap
{
    /// <summary>
    /// Contrato SOAP del servicio de autenticación. WSDL: /AuthService.svc?wsdl
    /// </summary>
    [ServiceContract(Namespace = SoapNamespace.Value, Name = "AuthService")]
    public interface IAuthService
    {
        [OperationContract(Name = "Register")]
        Task<UserResponse> RegisterAsync(RegisterRequest request);

        [OperationContract(Name = "Login")]
        Task<AuthToken> LoginAsync(LoginRequest request);

        /// <summary>La usan el resto de servicios para validar el token de cada petición.</summary>
        [OperationContract(Name = "ValidateToken")]
        Task<TokenValidation> ValidateTokenAsync(ValidateTokenRequest request);
    }
}
