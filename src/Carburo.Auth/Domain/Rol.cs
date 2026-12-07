using Carburo.Shared.Security;

namespace Carburo.Auth.Domain;

/// <summary>Rol almacenado. "No autenticado" no existe como rol: es no presentar token.</summary>
public class Rol
{
    public const int UserId = 1;
    public const int AdminId = 2;

    public int Id { get; set; }
    public required string Nombre { get; set; }

    public static readonly Rol[] Semilla =
    [
        new() { Id = UserId, Nombre = CarburoRoles.User },
        new() { Id = AdminId, Nombre = CarburoRoles.Admin }
    ];
}
