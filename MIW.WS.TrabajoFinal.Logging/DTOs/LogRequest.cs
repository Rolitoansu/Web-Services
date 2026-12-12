using System.ComponentModel.DataAnnotations;

namespace MIW.WS.TrabajoFinal.Logging.DTOs
{
    public record LogRequest(
        [Required, StringLength(200)] string Service,
        [Required(AllowEmptyStrings = true), StringLength(2000)] string Resource,
        [Required, StringLength(10)] string Method,
        [Required, StringLength(2100)] string Message,
        [Required, RegularExpression("^(Trace|Debug|Information|Warning|Error|Critical)$")] string Level);
}
