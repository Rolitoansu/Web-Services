using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using Xunit;

namespace IntegrationTests;

public sealed class Cluster : IAsyncLifetime
{
    public const string AdminEmail = "admin@trabajofinal.local";
    public const string AdminPassword = "Admin_Test_2026";
    private const string CertificatePassword = "pruebas";

    private readonly string _directory = Directory.CreateTempSubdirectory("miw-ws-").FullName;
    private readonly Dictionary<string, Process> _processes = new();
    private readonly StringBuilder _output = new();

    public bool AuthWithForeignCertificate { get; init; }

    public HttpClient Api { get; private set; } = null!;
    public HttpClient Auth { get; private set; } = null!;
    public HttpClient Logging { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        var certificate = CreateCertificate("shared.pfx");
        var authCertificate = AuthWithForeignCertificate ? CreateCertificate("foreign.pfx") : certificate;

        var logging = (Http: FreePort(), Https: FreePort());
        var auth = (Http: FreePort(), Https: FreePort());
        var api = (Http: FreePort(), Https: FreePort());

        var authEndpoint = $"https://localhost:{auth.Https}/AuthService.svc";
        var loggingEndpoint = $"https://localhost:{logging.Https}/api/logs";

        Start("Logging", logging, certificate, new()
        {
            ["ApplicationSettings__SecurityEndPoint"] = authEndpoint,
            ["ApplicationSettings__ApiKeys__api"] = "clave-api",
            ["ApplicationSettings__ApiKeys__auth"] = "clave-auth",
            ["ApplicationSettings__EnableSwagger"] = "true"
        });
        Start("Auth", auth, authCertificate, new()
        {
            ["ApplicationSettings__EnableLogging"] = "true",
            ["ApplicationSettings__LoggingEndPoint"] = loggingEndpoint,
            ["ApplicationSettings__LoggingApiKey"] = "clave-auth",
            ["ApplicationSettings__JwtSecret"] = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)),
            ["ApplicationSettings__AdminEmail"] = AdminEmail,
            ["ApplicationSettings__AdminPassword"] = AdminPassword
        });
        Start("Api", api, certificate, new()
        {
            ["ApplicationSettings__SecurityEndPoint"] = authEndpoint,
            ["ApplicationSettings__EnableLogging"] = "true",
            ["ApplicationSettings__LoggingEndPoint"] = loggingEndpoint,
            ["ApplicationSettings__LoggingApiKey"] = "clave-api",
            ["ApplicationSettings__SeedFile"] = Path.Combine(AppContext.BaseDirectory, "Data", "estaciones.json"),
            ["ApplicationSettings__EnableSwagger"] = "true"
        });

        Api = Client(api.Http);
        Auth = Client(auth.Http);
        Logging = Client(logging.Http);

        await WaitForAsync(async () => (await Logging.GetAsync("/health")).IsSuccessStatusCode);
        await WaitForAsync(async () => (await Auth.GetAsync("/health")).IsSuccessStatusCode);
        await WaitForAsync(async () =>
            (await Api.GetFromJsonAsync<JsonElement>("/api/v1/gas-stations")).GetProperty("totalItems").GetInt32() > 0);
    }

    public Task DisposeAsync()
    {
        foreach (var name in _processes.Keys.ToList()) Stop(name);
        Directory.Delete(_directory, recursive: true);
        return Task.CompletedTask;
    }

    public void Stop(string name)
    {
        if (!_processes.Remove(name, out var process)) return;
        process.Kill(entireProcessTree: true);
        process.WaitForExit();
        process.Dispose();
    }

    public async Task<string> LoginAsync(string email = AdminEmail, string password = AdminPassword)
    {
        var response = await Api.PostAsJsonAsync("/api/v1/auth/login", new { email, password });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString()!;
    }

    public async Task<(long Id, string Email, string Token)> CreateUserAsync()
    {
        var email = $"usuario-{Guid.NewGuid():N}@pruebas.local";
        var response = await Api.PostAsJsonAsync("/api/v1/auth/register", new { name = "Usuario", email, password = "Clave_1234" });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var id = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt64();
        return (id, email, await LoginAsync(email, "Clave_1234"));
    }

    public static Task<HttpResponseMessage> SendAsync(HttpClient client, HttpMethod method, string url, string? token = null,
        object? body = null, params (string Name, string Value)[] headers)
    {
        var request = new HttpRequestMessage(method, url);
        if (token is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null) request.Content = JsonContent.Create(body);
        foreach (var (name, value) in headers) request.Headers.Add(name, value);
        return client.SendAsync(request);
    }

    public async Task WaitForAsync(Func<Task<bool>> condition)
    {
        for (var attempt = 0; attempt < 600; attempt++)
        {
            try
            {
                if (await condition()) return;
            }
            catch (HttpRequestException)
            {
            }
            await Task.Delay(100);
        }
        throw new TimeoutException("La condición no se ha cumplido. Salida de los servicios:\n" + _output);
    }

    private string CreateCertificate(string file)
    {
        using var key = RSA.Create(2048);
        var request = new CertificateRequest("CN=trabajofinal", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(30));
        var path = Path.Combine(_directory, file);
        File.WriteAllBytes(path, certificate.Export(X509ContentType.Pkcs12, CertificatePassword));
        return path;
    }

    private void Start(string name, (int Http, int Https) ports, string certificate, Dictionary<string, string> settings)
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(root.FullName, "MIW.WS.TrabajoFinal.sln"))) root = root.Parent!;
        var configuration = new DirectoryInfo(AppContext.BaseDirectory).Parent!.Name;
        var project = $"MIW.WS.TrabajoFinal.{name}";
        var output = Path.Combine(root.FullName, project, "bin", configuration, "net9.0");

        var info = new ProcessStartInfo("dotnet", $"{project}.dll")
        {
            WorkingDirectory = output,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        settings["ASPNETCORE_ENVIRONMENT"] = "Production";
        settings["ASPNETCORE_URLS"] = $"http://localhost:{ports.Http};https://localhost:{ports.Https}";
        settings["Kestrel__Certificates__Default__Path"] = certificate;
        settings["Kestrel__Certificates__Default__Password"] = CertificatePassword;
        settings["ConnectionStrings__DefaultConnection"] = $"Data Source={Path.Combine(_directory, name + ".db")}";
        foreach (var (key, value) in settings) info.Environment[key] = value;

        var process = Process.Start(info)!;
        process.OutputDataReceived += (_, e) => { lock (_output) _output.AppendLine($"[{name}] {e.Data}"); };
        process.ErrorDataReceived += (_, e) => { lock (_output) _output.AppendLine($"[{name}] {e.Data}"); };
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        _processes[name] = process;
    }

    private static HttpClient Client(int port) => new() { BaseAddress = new Uri($"http://localhost:{port}") };

    private static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
