using System.Net;
using System.Security.Cryptography.X509Certificates;
using System.ServiceModel;
using System.ServiceModel.Channels;
using System.ServiceModel.Security;
using MIW.WS.TrabajoFinal.Web.Models;
using MIW.WS.TrabajoFinal.Web.Services.Soap;

namespace MIW.WS.TrabajoFinal.Web.Services
{
    /// <summary>
    /// Cliente del servicio SOAP de autenticación (ApplicationSettings:SecurityEndPoint).
    /// Las operaciones de administración envían el token del usuario en la cabecera HTTP Authorization.
    /// </summary>
    public class AuthService
    {
        private readonly IConfiguration _configuration;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public AuthService(IConfiguration configuration, IHttpContextAccessor httpContextAccessor)
        {
            _configuration = configuration;
            _httpContextAccessor = httpContextAccessor;
        }

        public Task<AuthToken> LoginAsync(string email, string password) =>
            CallAsync(c => c.LoginAsync(new LoginRequest { Email = email, Password = password }));

        public Task<UserResponse> RegisterAsync(string name, string email, string password) =>
            CallAsync(c => c.RegisterAsync(new RegisterRequest { Name = name, Email = email, Password = password }));

        public Task<TokenValidation> ValidateTokenAsync(string token) =>
            CallAsync(c => c.ValidateTokenAsync(new ValidateTokenRequest { Token = token }));

        public async Task<PagedResult<AdminUser>> ListUsersAsync(int page, int limit, string? search, string? role)
        {
            var result = await CallAsync(c => c.ListUsersAsync(new ListUsersRequest
                { Page = page, Limit = limit, Search = search, Role = role }), withToken: true);
            return new PagedResult<AdminUser>(
                result.Items.Select(u => new AdminUser(u.Id, u.Name, u.Email, u.Role, u.CreatedAt)).ToList(),
                result.Page, result.Limit, result.TotalItems, result.TotalPages);
        }

        public Task ChangeRoleAsync(long userId, string role) =>
            CallAsync(c => c.ChangeRoleAsync(new ChangeRoleRequest { UserId = userId, Role = role }), withToken: true);

        public Task DeleteUserAsync(long userId) =>
            CallAsync(c => c.DeleteUserAsync(new DeleteUserRequest { UserId = userId }), withToken: true);

        private async Task<T> CallAsync<T>(Func<IAuthService, Task<T>> operation, bool withToken = false)
        {
            var endpoint = new Uri(_configuration.GetValue<string>("ApplicationSettings:SecurityEndPoint")
                                   ?? throw new ArgumentNullException("Mandatory parameter", "ApplicationSettings:SecurityEndPoint"));
            Binding binding = endpoint.Scheme == Uri.UriSchemeHttps
                ? new BasicHttpBinding(BasicHttpSecurityMode.Transport)
                : new BasicHttpBinding(BasicHttpSecurityMode.None);

            var factory = new ChannelFactory<IAuthService>(binding, new EndpointAddress(endpoint));
            factory.Credentials.ServiceCertificate.SslCertificateAuthentication = new X509ServiceCertificateAuthentication
            {
                CertificateValidationMode = X509CertificateValidationMode.None,
                RevocationMode = X509RevocationMode.NoCheck
            };
            var channel = factory.CreateChannel();

            try
            {
                Task<T> call;
                // La cabecera HTTP se añade dentro de un OperationContextScope; la llamada se espera fuera
                // del scope porque este no puede cerrarse desde otro hilo.
                using (new OperationContextScope((IContextChannel)channel))
                {
                    if (withToken)
                    {
                        var token = _httpContextAccessor.HttpContext?.User.FindFirst("AccessToken")?.Value;
                        var http = new HttpRequestMessageProperty();
                        http.Headers[HttpRequestHeader.Authorization] = "Bearer " + token;
                        OperationContext.Current.OutgoingMessageProperties[HttpRequestMessageProperty.Name] = http;
                    }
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
                    _ => 400
                };
                throw new BackendException(status, ex.Message);
            }
            catch (CommunicationException)
            {
                ((IClientChannel)channel).Abort();
                factory.Abort();
                throw new BackendException(503, "No se ha podido conectar con el servicio de autenticación. Inténtalo de nuevo en unos minutos.");
            }
            catch (TimeoutException)
            {
                ((IClientChannel)channel).Abort();
                factory.Abort();
                throw new BackendException(503, "El servicio de autenticación no responde. Inténtalo de nuevo en unos minutos.");
            }
        }
    }
}
