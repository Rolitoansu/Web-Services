namespace Carburo.Shared.Security;

/// <summary>
/// Roles del sistema. El "no autenticado" no es un rol almacenado: es simplemente
/// una petición sin token (endpoints con [AllowAnonymous]).
/// </summary>
public static class CarburoRoles
{
    public const string User = "User";
    public const string Admin = "Admin";

    /// <summary>Rol asignado a otros microservicios que se autentican por API key.</summary>
    public const string Service = "Service";
}

public static class CarburoPolicies
{
    /// <summary>Usuario final autenticado con JWT (User o Admin).</summary>
    public const string Authenticated = "Authenticated";

    /// <summary>Solo administradores (JWT con rol Admin).</summary>
    public const string AdminOnly = "AdminOnly";

    /// <summary>Solo otros microservicios (API key).</summary>
    public const string ServiceOnly = "ServiceOnly";
}

public static class CarburoClaims
{
    public const string Subject = "sub";
    public const string Role = "role";
    public const string Name = "name";
    public const string Email = "email";
}
