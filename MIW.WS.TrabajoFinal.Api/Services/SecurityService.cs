using System.Net;
using System.Net.Security;
using System.Security.Claims;
using System.Security.Cryptography.X509Certificates;
using System.IdentityModel.Selectors;
using System.IdentityModel.Tokens;
using System.ServiceModel;
using System.ServiceModel.Channels;
using System.ServiceModel.Security;
using MIW.WS.TrabajoFinal.Api.Services.Soap;

namespace MIW.WS.TrabajoFinal.Api.Services
{
    public class AuthServiceException : Exception
    {
        public int StatusCode { get; }

        public AuthServiceException(int statusCode, string message) : base(message)
        {
            StatusCode = statusCode;
        }
    }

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
        private readonly IHttpContextAccessor _httpContextAccessor;

        public SecurityService(IConfiguration configuration, IHttpContextAccessor httpContextAccessor)
        {
            _configuration = configuration;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<List<Claim>?> ValidateTokenAsync(string token)
        {
            TokenValidation response;
            Task<TokenValidation> Validate() => CallAsync(c => c.ValidateTokenAsync(new ValidateTokenRequest { Token = token }));
            try
            {
                response = await Validate();
            }
            catch (AuthServiceException ex) when (ex.StatusCode == 503)
            {
                await Task.Delay(200);
                response = await Validate();
            }
            catch (AuthServiceException ex)
            {
                Console.Error.WriteLine($"Error validando el token contra Auth: {ex.Message}");
                return null;
            }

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

        public Task<AuthToken> LoginAsync(string email, string password) =>
            CallAsync(c => c.LoginAsync(new LoginRequest { Email = email, Password = password }));

        public Task<UserResponse> RegisterAsync(string name, string email, string password) =>
            CallAsync(c => c.RegisterAsync(new RegisterRequest { Name = name, Email = email, Password = password }));

        public Task<UserPage> ListUsersAsync(string token, int page, int limit, string? search, string? role) =>
            CallAsync(c => c.ListUsersAsync(new ListUsersRequest { Page = page, Limit = limit, Search = search, Role = role }), token);

        public Task<UserResponse> ChangeRoleAsync(string token, long userId, string role) =>
            CallAsync(c => c.ChangeRoleAsync(new ChangeRoleRequest { UserId = userId, Role = role }), token);

        public Task<OperationResult> DeleteUserAsync(string token, long userId) =>
            CallAsync(c => c.DeleteUserAsync(new DeleteUserRequest { UserId = userId }), token);

        private async Task<T> CallAsync<T>(Func<IAuthService, Task<T>> operation, string? token = null)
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
                Task<T> call;
                using (new OperationContextScope((IContextChannel)channel))
                {
                    var http = new HttpRequestMessageProperty();
                    if (token is not null) http.Headers[HttpRequestHeader.Authorization] = "Bearer " + token;
                    var correlationId = CorrelationId.Get(_httpContextAccessor.HttpContext);
                    if (correlationId is not null) http.Headers[CorrelationId.HeaderName] = correlationId;
                    OperationContext.Current.OutgoingMessageProperties[HttpRequestMessageProperty.Name] = http;
                    call = operation(channel);
                }
                var result = await call;
                ((IClientChannel)channel).Close();
                factory.Close();
                return result;
            }
            catch (FaultException ex)
            {
                ((IClientChannel)channel).Abort();
                factory.Abort();
                var status = ex.Code?.Name switch
                {
                    "Unauthenticated" or "InvalidCredentials" => 401,
                    "Forbidden" => 403,
                    "UserNotFound" => 404,
                    "EmailAlreadyRegistered" => 409,
                    "TooManyAttempts" => 429,
                    _ => 400
                };
                throw new AuthServiceException(status, ex.Message);
            }
            catch (Exception ex) when (ex is CommunicationException or TimeoutException)
            {
                ((IClientChannel)channel).Abort();
                factory.Abort();
                throw new AuthServiceException(503, "El servicio de autenticación no está disponible.");
            }
        }
    }
}
