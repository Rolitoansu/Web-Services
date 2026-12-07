namespace Carburo.Auth.Domain;

public class Usuario
{
    public Guid Id { get; set; }
    public required string Email { get; set; }

    /// <summary>Email en mayúsculas para búsquedas y unicidad sin distinguir mayúsculas.</summary>
    public required string EmailNormalizado { get; set; }

    public required string Nombre { get; set; }

    /// <summary>Hash PBKDF2 con sal (PasswordHasher de ASP.NET Core Identity). Nunca la contraseña.</summary>
    public string PasswordHash { get; set; } = "";

    public int RolId { get; set; }
    public Rol Rol { get; set; } = null!;

    public bool Activo { get; set; } = true;
    public DateTimeOffset CreadoEn { get; set; }
    public DateTimeOffset? UltimoLogin { get; set; }

    /// <summary>Bloqueo temporal tras varios intentos fallidos (protección contra fuerza bruta).</summary>
    public int IntentosFallidos { get; set; }
    public DateTimeOffset? BloqueadoHasta { get; set; }

    public ICollection<RefreshToken> RefreshTokens { get; } = new List<RefreshToken>();
}
