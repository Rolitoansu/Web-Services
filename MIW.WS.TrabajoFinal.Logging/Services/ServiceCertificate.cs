using System.Net.Security;
using System.Security.Cryptography.X509Certificates;

namespace MIW.WS.TrabajoFinal.Logging.Services
{
    public static class ServiceCertificate
    {
        private static string? _thumbprint;

        public static void Initialize(IConfiguration configuration)
        {
            var path = configuration["Kestrel:Certificates:Default:Path"];
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;

            using var certificate = X509CertificateLoader.LoadPkcs12FromFile(
                path, configuration["Kestrel:Certificates:Default:Password"]);
            _thumbprint = certificate.Thumbprint;
        }

        public static bool IsTrusted(X509Certificate? certificate, SslPolicyErrors errors) =>
            errors == SslPolicyErrors.None ||
            (certificate is not null && _thumbprint is not null &&
             string.Equals(certificate.GetCertHashString(), _thumbprint, StringComparison.OrdinalIgnoreCase));
    }
}
