using System.Runtime.Serialization;
using CoreWCF;

namespace Carburo.Auth.Soap;

internal static class Ns
{
    public const string Value = "http://carburo.asturias/auth/v1";
}

/// <summary>
/// Contrato SOAP del servicio de autenticación (WSDL en <c>/AuthService.svc?wsdl</c>).
/// <list type="bullet">
/// <item>Anónimo: Register, Login, RefreshToken, ValidateToken.</item>
/// <item>Autenticado (cabecera HTTP <c>Authorization: Bearer</c>): GetMyProfile, ChangePassword, Logout.</item>
/// <item>Admin: ListUsers, ChangeRole, SetUserActive.</item>
/// </list>
/// Los errores se devuelven como SOAP Fault tipado (<see cref="AuthFault"/>).
/// </summary>
[ServiceContract(Namespace = Ns.Value, Name = "AuthService")]
public interface IAuthService
{
    [OperationContract(Name = "Register"), FaultContract(typeof(AuthFault))]
    Task<AuthResult> RegisterAsync(RegisterRequest request);

    [OperationContract(Name = "Login"), FaultContract(typeof(AuthFault))]
    Task<AuthResult> LoginAsync(LoginRequest request);

    [OperationContract(Name = "RefreshToken"), FaultContract(typeof(AuthFault))]
    Task<AuthResult> RefreshTokenAsync(RefreshTokenRequest request);

    [OperationContract(Name = "Logout"), FaultContract(typeof(AuthFault))]
    Task<OperationResult> LogoutAsync(RefreshTokenRequest request);

    [OperationContract(Name = "ValidateToken")]
    Task<TokenValidation> ValidateTokenAsync(ValidateTokenRequest request);

    [OperationContract(Name = "GetMyProfile"), FaultContract(typeof(AuthFault))]
    Task<UserProfile> GetMyProfileAsync();

    [OperationContract(Name = "ChangePassword"), FaultContract(typeof(AuthFault))]
    Task<OperationResult> ChangePasswordAsync(ChangePasswordRequest request);

    [OperationContract(Name = "ListUsers"), FaultContract(typeof(AuthFault))]
    Task<UserPage> ListUsersAsync(ListUsersRequest request);

    [OperationContract(Name = "ChangeRole"), FaultContract(typeof(AuthFault))]
    Task<UserProfile> ChangeRoleAsync(ChangeRoleRequest request);

    [OperationContract(Name = "SetUserActive"), FaultContract(typeof(AuthFault))]
    Task<UserProfile> SetUserActiveAsync(SetUserActiveRequest request);
}

[DataContract(Namespace = Ns.Value)]
public sealed class RegisterRequest
{
    [DataMember(IsRequired = true, Order = 1)] public string Email { get; set; } = "";
    [DataMember(IsRequired = true, Order = 2)] public string Name { get; set; } = "";
    [DataMember(IsRequired = true, Order = 3)] public string Password { get; set; } = "";
}

[DataContract(Namespace = Ns.Value)]
public sealed class LoginRequest
{
    [DataMember(IsRequired = true, Order = 1)] public string Email { get; set; } = "";
    [DataMember(IsRequired = true, Order = 2)] public string Password { get; set; } = "";
}

[DataContract(Namespace = Ns.Value)]
public sealed class RefreshTokenRequest
{
    [DataMember(IsRequired = true, Order = 1)] public string RefreshToken { get; set; } = "";
}

[DataContract(Namespace = Ns.Value)]
public sealed class ValidateTokenRequest
{
    [DataMember(IsRequired = true, Order = 1)] public string AccessToken { get; set; } = "";
}

[DataContract(Namespace = Ns.Value)]
public sealed class ChangePasswordRequest
{
    [DataMember(IsRequired = true, Order = 1)] public string CurrentPassword { get; set; } = "";
    [DataMember(IsRequired = true, Order = 2)] public string NewPassword { get; set; } = "";
}

[DataContract(Namespace = Ns.Value)]
public sealed class ListUsersRequest
{
    [DataMember(Order = 1)] public int Page { get; set; } = 1;
    [DataMember(Order = 2)] public int PageSize { get; set; } = 20;
    /// <summary>Filtro opcional por email o nombre.</summary>
    [DataMember(Order = 3)] public string? Search { get; set; }
    /// <summary>Filtro opcional por rol (User/Admin).</summary>
    [DataMember(Order = 4)] public string? Role { get; set; }
}

[DataContract(Namespace = Ns.Value)]
public sealed class ChangeRoleRequest
{
    [DataMember(IsRequired = true, Order = 1)] public Guid UserId { get; set; }
    [DataMember(IsRequired = true, Order = 2)] public string Role { get; set; } = "";
}

[DataContract(Namespace = Ns.Value)]
public sealed class SetUserActiveRequest
{
    [DataMember(IsRequired = true, Order = 1)] public Guid UserId { get; set; }
    [DataMember(IsRequired = true, Order = 2)] public bool Active { get; set; }
}

[DataContract(Namespace = Ns.Value)]
public sealed class AuthResult
{
    [DataMember(Order = 1)] public string AccessToken { get; set; } = "";
    [DataMember(Order = 2)] public string TokenType { get; set; } = "Bearer";
    [DataMember(Order = 3)] public DateTimeOffset AccessTokenExpiresAt { get; set; }
    [DataMember(Order = 4)] public string RefreshToken { get; set; } = "";
    [DataMember(Order = 5)] public DateTimeOffset RefreshTokenExpiresAt { get; set; }
    [DataMember(Order = 6)] public UserProfile User { get; set; } = new();
}

[DataContract(Namespace = Ns.Value)]
public sealed class UserProfile
{
    [DataMember(Order = 1)] public Guid Id { get; set; }
    [DataMember(Order = 2)] public string Email { get; set; } = "";
    [DataMember(Order = 3)] public string Name { get; set; } = "";
    [DataMember(Order = 4)] public string Role { get; set; } = "";
    [DataMember(Order = 5)] public bool Active { get; set; }
    [DataMember(Order = 6)] public DateTimeOffset CreatedAt { get; set; }
    [DataMember(Order = 7)] public DateTimeOffset? LastLoginAt { get; set; }
}

[DataContract(Namespace = Ns.Value)]
public sealed class UserPage
{
    [DataMember(Order = 1)] public List<UserProfile> Items { get; set; } = [];
    [DataMember(Order = 2)] public int Page { get; set; }
    [DataMember(Order = 3)] public int PageSize { get; set; }
    [DataMember(Order = 4)] public long TotalItems { get; set; }
    [DataMember(Order = 5)] public int TotalPages { get; set; }
}

[DataContract(Namespace = Ns.Value)]
public sealed class TokenValidation
{
    [DataMember(Order = 1)] public bool IsValid { get; set; }
    [DataMember(Order = 2)] public Guid? UserId { get; set; }
    [DataMember(Order = 3)] public string? Email { get; set; }
    [DataMember(Order = 4)] public string? Role { get; set; }
    [DataMember(Order = 5)] public DateTimeOffset? ExpiresAt { get; set; }
}

[DataContract(Namespace = Ns.Value)]
public sealed class OperationResult
{
    [DataMember(Order = 1)] public bool Success { get; set; } = true;
    [DataMember(Order = 2)] public string Message { get; set; } = "";
}

/// <summary>Detalle tipado de los SOAP Faults.</summary>
[DataContract(Namespace = Ns.Value)]
public sealed class AuthFault
{
    /// <summary>
    /// VALIDATION_ERROR, EMAIL_ALREADY_REGISTERED, INVALID_CREDENTIALS, ACCOUNT_LOCKED,
    /// ACCOUNT_DISABLED, INVALID_REFRESH_TOKEN, UNAUTHENTICATED, FORBIDDEN, USER_NOT_FOUND.
    /// </summary>
    [DataMember(Order = 1)] public string Code { get; set; } = "";
    [DataMember(Order = 2)] public string Message { get; set; } = "";
}
