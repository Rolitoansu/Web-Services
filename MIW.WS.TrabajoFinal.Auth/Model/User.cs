using System.ComponentModel.DataAnnotations;

namespace MIW.WS.TrabajoFinal.Auth.Model
{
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
