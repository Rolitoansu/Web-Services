using System.Security.Cryptography;
using System.Text;

namespace MIW.WS.TrabajoFinal.Logging.Services
{
    public class ApiKeyService
    {
        public const string HeaderName = "X-Api-Key";
        private readonly IConfiguration _configuration;

        public ApiKeyService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public string? Validate(string? apiKey)
        {
            if (string.IsNullOrEmpty(apiKey)) return null;
            var provided = Encoding.UTF8.GetBytes(apiKey);

            foreach (var entry in _configuration.GetSection("ApplicationSettings:ApiKeys").GetChildren())
            {
                if (string.IsNullOrEmpty(entry.Value)) continue;
                // Comparación en tiempo constante
                if (CryptographicOperations.FixedTimeEquals(provided, Encoding.UTF8.GetBytes(entry.Value)))
                    return entry.Key;
            }
            return null;
        }
    }
}
