using CoreWCF;
using MIW.WS.TrabajoFinal.Auth.Payloads;

namespace MIW.WS.TrabajoFinal.Auth.Soap
{
    [ServiceContract(Namespace = SoapNamespace.Value, Name = "AuthService")]
    public interface IAuthService
    {
        [OperationContract(Name = "Register")]
        Task<UserResponse> RegisterAsync(RegisterRequest request);

        [OperationContract(Name = "Login")]
        Task<AuthToken> LoginAsync(LoginRequest request);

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
