namespace Carburo.Auth.Domain;

/// <summary>
/// Refresh token emitido a un usuario. Solo se guarda su hash SHA-256: si se filtrase la BD
/// los tokens no se podrían usar. Se rotan en cada uso y se revocan en logout o cambio de rol.
/// </summary>
public class RefreshToken
{
    public Guid Id { get; set; }
    public Guid UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;

    public required string TokenHash { get; set; }
    public DateTimeOffset CreadoEn { get; set; }
    public DateTimeOffset ExpiraEn { get; set; }
    public DateTimeOffset? RevocadoEn { get; set; }

    public bool EstaActivo(DateTimeOffset ahora) => RevocadoEn is null && ExpiraEn > ahora;
}
