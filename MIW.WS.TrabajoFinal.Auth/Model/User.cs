using System.ComponentModel.DataAnnotations;

namespace MIW.WS.TrabajoFinal.Auth.Model
{
    /// <summary>
    /// Roles almacenados. El tercer rol, "no autenticado", no se guarda:
    /// es simplemente una petición sin token.
    /// </summary>
    public enum Role
    {
        User,
        Admin
    }

    public class User : IEquatable<User?>
    {
        [Key]
        public long Id { get; set; }

        [Required, MaxLength(50)]
        public string Name { get; set; } = null!;

        [Required, EmailAddress, MaxLength(256)]
        public string Email { get; set; } = null!;

        /// <summary>Hash de la contraseña (PasswordHasher de ASP.NET Core Identity), nunca la contraseña.</summary>
        [Required]
        public string Password { get; set; } = null!;

        public Role Role { get; set; } = Role.User;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public User() { }

        public User(string name, string email, string password, Role role = Role.User)
        {
            Name = name;
            Email = email;
            Password = password;
            Role = role;
        }

        public override bool Equals(object? obj) => Equals(obj as User);

        public bool Equals(User? other) => other is not null && Id == other.Id;

        public override int GetHashCode() => HashCode.Combine(Id);
    }
}
