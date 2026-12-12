using System.IdentityModel.Selectors;
using System.IdentityModel.Tokens;
using System.Net.Security;
using System.Security.Claims;
using System.Security.Cryptography.X509Certificates;
using System.ServiceModel;
using System.ServiceModel.Channels;
using System.ServiceModel.Security;
using MIW.WS.TrabajoFinal.Logging.Services.Soap;

namespace MIW.WS.TrabajoFinal.Logging.Services
{
    internal sealed class PinnedCertificateValidator : X509CertificateValidator
    {
        public override void Validate(X509Certificate2 certificate)
        {
            using var chain = new X509Chain();
            var errors = chain.Build(certificate) ? SslPolicyErrors.None : SslPolicyErrors.RemoteCertificateChainErrors;
            if (!ServiceCertificate.IsTrusted(certificate, errors))
                throw new SecurityTokenValidationException("Certificado del servicio Auth no reconocido.");
        }
    }

    public class SecurityService
    {
        private readonly IConfiguration _configuration;

        public SecurityService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task<List<Claim>?> ValidateTokenAsync(string token)
        {
            var endpoint = new Uri(_configuration.GetValue<string>("ApplicationSettings:SecurityEndPoint")
                                   ?? throw new ArgumentNullException("Mandatory parameter", "ApplicationSettings:SecurityEndPoint"));

            Binding binding = endpoint.Scheme == Uri.UriSchemeHttps
                ? new BasicHttpBinding(BasicHttpSecurityMode.Transport)
                : new BasicHttpBinding(BasicHttpSecurityMode.None);
            binding.OpenTimeout = binding.SendTimeout = TimeSpan.FromSeconds(5);

            var factory = new ChannelFactory<IAuthService>(binding, new EndpointAddress(endpoint));
            factory.Credentials.ServiceCertificate.SslCertificateAuthentication = new X509ServiceCertificateAuthentication
            {
                CertificateValidationMode = X509CertificateValidationMode.Custom,
                CustomCertificateValidator = new PinnedCertificateValidator(),
                RevocationMode = X509RevocationMode.NoCheck
            };

            var channel = factory.CreateChannel();
            try
            {
                var response = await channel.ValidateTokenAsync(new ValidateTokenRequest { Token = token });
                ((IClientChannel)channel).Close();
                factory.Close();

                if (!response.IsValid) return null;

                var claims = new List<Claim>
                {
                    new(ClaimTypes.NameIdentifier, response.Sub ?? string.Empty),
                    new(ClaimTypes.Name, response.Name ?? string.Empty),
                    new(ClaimTypes.Email, response.Email ?? string.Empty)
                };
                if (!string.IsNullOrEmpty(response.Role)) claims.Add(new Claim(ClaimTypes.Role, response.Role));
                return claims;
            }
            catch (Exception ex) when (ex is CommunicationException and not FaultException or TimeoutException)
            {
                ((IClientChannel)channel).Abort();
                factory.Abort();
                Console.Error.WriteLine($"Auth no disponible: {ex.Message}");
                throw;
            }
            catch (Exception ex)
            {
                ((IClientChannel)channel).Abort();
                factory.Abort();
                Console.Error.WriteLine($"Error validando el token contra Auth: {ex.Message}");
                return null;
            }
        }
    }
}
