using System.ServiceModel;

// Copia del contrato SOAP de MIW.WS.TrabajoFinal.Auth (Soap/IAuthService.cs).
namespace MIW.WS.TrabajoFinal.Web.Services.Soap
{
    /// <summary>
    /// Contrato SOAP del servicio de autenticación. WSDL: /AuthService.svc?wsdl
    /// <para>Anónimas: Register, Login, ValidateToken.</para>
    /// <para>Solo admin (cabecera HTTP "Authorization: Bearer token"): ListUsers, ChangeRole, DeleteUser.</para>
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

        [OperationContract(Name = "ListUsers")]
        Task<UserPage> ListUsersAsync(ListUsersRequest request);

        [OperationContract(Name = "ChangeRole")]
        Task<UserResponse> ChangeRoleAsync(ChangeRoleRequest request);

        [OperationContract(Name = "DeleteUser")]
        Task<OperationResult> DeleteUserAsync(DeleteUserRequest request);
    }
}
