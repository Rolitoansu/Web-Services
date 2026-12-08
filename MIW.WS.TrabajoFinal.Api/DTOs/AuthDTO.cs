using System.ComponentModel.DataAnnotations;

namespace MIW.WS.TrabajoFinal.Api.DTOs
{
    public record LoginRequestDTO([Required, EmailAddress] string Email, [Required] string Password);

    public record RegisterRequestDTO(
        [Required, StringLength(50, MinimumLength = 2)] string Name,
        [Required, EmailAddress] string Email,
        [Required, StringLength(128, MinimumLength = 8)] string Password);

    public record TokenDTO(string AccessToken, string TokenType, int ExpiresIn);

    public record AdminUserDTO(long Id, string Name, string Email, string Role, DateTime CreatedAt);

    public record ChangeRoleRequestDTO([Required, RegularExpression("^(User|Admin)$")] string Role);
}
