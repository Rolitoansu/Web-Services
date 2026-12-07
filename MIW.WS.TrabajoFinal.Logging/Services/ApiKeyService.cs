using System.Security.Cryptography;
using System.Text;

namespace MIW.WS.TrabajoFinal.Logging.Services
{
    /// <summary>
    /// Comprueba la cabecera X-Api-Key de los servicios que envían logs contra
    /// ApplicationSettings:ApiKeys (nombre del servicio → clave).
    /// </summary>
    public class ApiKeyService
    {
        public const string HeaderName = "X-Api-Key";
        private readonly IConfiguration _configuration;

        public ApiKeyService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        /// <summary>Nombre del servicio al que pertenece la clave, o null si no es válida.</summary>
        public string? Validate(string? apiKey)
        {
            if (string.IsNullOrEmpty(apiKey)) return null;
            var provided = Encoding.UTF8.GetBytes(apiKey);

            foreach (var entry in _configuration.GetSection("ApplicationSettings:ApiKeys").GetChildren())
            {
                if (string.IsNullOrEmpty(entry.Value)) continue;
                // Comparación en tiempo constante para no dar pistas por el tiempo de respuesta.
                if (CryptographicOperations.FixedTimeEquals(provided, Encoding.UTF8.GetBytes(entry.Value)))
                    return entry.Key;
            }
            return null;
        }
    }
}
