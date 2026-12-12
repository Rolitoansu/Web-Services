using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Xunit;
using static IntegrationTests.Cluster;

namespace IntegrationTests;

public class ApiTests(Cluster cluster) : IClassFixture<Cluster>
{
    private const string Stations = "/api/v1/gas-stations";
    private const string Favourites = "/api/v1/users/favourites/gas-stations";

    private static object NewStation() => new
    {
        name = "PRUEBA", address = "CALLE NUEVA, 1", locality = "OVIEDO", postalCode = "33001", municipalityId = 3456,
        latitude = 43.36, longitude = -5.84, schedule = "L-D: 24H", prices = new[] { new { fuelId = 6, price = 1.399 } }
    };

    private static Task<JsonElement> Json(HttpResponseMessage response) => response.Content.ReadFromJsonAsync<JsonElement>();

    [Fact]
    public async Task FiltraYOrdenaPorPrecio()
    {
        var page = await cluster.Api.GetFromJsonAsync<JsonElement>($"{Stations}?fuelId=6&sort=price-asc&limit=2&municipalityId=3456");

        Assert.Equal(2, page.GetProperty("totalItems").GetInt32());
        Assert.Equal(["ALSA", "REPSOL"], page.GetProperty("items").EnumerateArray().Select(s => s.GetProperty("name").GetString()));
    }

    [Theory]
    [InlineData(Stations + "?limit=101", HttpStatusCode.BadRequest)]
    [InlineData(Stations + "?page=0", HttpStatusCode.BadRequest)]
    [InlineData(Stations + "?sort=price-asc", HttpStatusCode.BadRequest)]
    [InlineData(Stations + "?fuelId=999", HttpStatusCode.BadRequest)]
    [InlineData(Stations + "/999999", HttpStatusCode.NotFound)]
    [InlineData("/api/v1/no-existe", HttpStatusCode.NotFound)]
    public async Task PeticionesIncorrectas(string url, HttpStatusCode expected)
    {
        var response = await cluster.Api.GetAsync(url);

        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Registro()
    {
        var user = await cluster.CreateUserAsync();

        var duplicate = await cluster.Api.PostAsJsonAsync("/api/v1/auth/register", new { name = "Otro", email = user.Email, password = "Clave_1234" });
        var weak = await cluster.Api.PostAsJsonAsync("/api/v1/auth/register", new { name = "Otro", email = "corta@pruebas.local", password = "123" });
        var me = await Json(await SendAsync(cluster.Api, HttpMethod.Get, "/api/v1/users/me", user.Token));

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, weak.StatusCode);
        Assert.Equal("User", me.GetProperty("role").GetString());
    }

    [Fact]
    public async Task BloqueoTrasCincoFallos()
    {
        var user = await cluster.CreateUserAsync();
        Task<HttpResponseMessage> Login(string password) =>
            cluster.Api.PostAsJsonAsync("/api/v1/auth/login", new { email = user.Email, password });

        for (var i = 0; i < 5; i++)
            Assert.Equal(HttpStatusCode.Unauthorized, (await Login("incorrecta")).StatusCode);

        Assert.Equal(HttpStatusCode.TooManyRequests, (await Login("Clave_1234")).StatusCode);
    }

    [Fact]
    public async Task PermisosDeAdministrador()
    {
        var user = await cluster.CreateUserAsync();
        var tampered = user.Token[..^4] + (user.Token.EndsWith("AAAA") ? "BBBB" : "AAAA");

        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(cluster.Api, HttpMethod.Post, Stations, body: NewStation())).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(cluster.Api, HttpMethod.Post, Stations, tampered, NewStation())).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(cluster.Api, HttpMethod.Post, Stations, user.Token, NewStation())).StatusCode);
    }

    [Fact]
    public async Task AltaModificacionYBajaDeEstacion()
    {
        var admin = await cluster.LoginAsync();

        var created = await SendAsync(cluster.Api, HttpMethod.Post, Stations, admin, NewStation());
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var url = created.Headers.Location!.PathAndQuery;

        var updated = await SendAsync(cluster.Api, HttpMethod.Put, url, admin, NewStation());
        var deleted = await SendAsync(cluster.Api, HttpMethod.Delete, url, admin);

        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await cluster.Api.GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task EditarSoloFechaLosPreciosQueCambian()
    {
        var admin = await cluster.LoginAsync();
        var list = await cluster.Api.GetFromJsonAsync<JsonElement>($"{Stations}?search=repsol");
        var url = $"{Stations}/{list.GetProperty("items")[0].GetProperty("id").GetInt32()}";
        var station = await cluster.Api.GetFromJsonAsync<JsonElement>(url);
        var prices = station.GetProperty("prices").EnumerateArray()
            .ToDictionary(p => p.GetProperty("fuelId").GetInt32(), p => p.GetProperty("price").GetDecimal());
        prices[1] += 0.01m;

        var response = await SendAsync(cluster.Api, HttpMethod.Put, url, admin, new
        {
            name = "REPSOL", address = "CALLE URÍA, 1", locality = "OVIEDO", postalCode = "33001", municipalityId = 3456,
            latitude = 43.3614, longitude = -5.8494, schedule = "L-D: 24H",
            prices = prices.Select(p => new { fuelId = p.Key, price = p.Value })
        });
        var dates = (await Json(response)).GetProperty("prices").EnumerateArray()
            .ToDictionary(p => p.GetProperty("fuelId").GetInt32(), p => p.GetProperty("date").GetString());

        Assert.Equal("2026-12-01", dates[6]);
        Assert.Equal(DateTime.Now.ToString("yyyy-MM-dd"), dates[1]);
    }

    [Fact]
    public async Task EstacionSinCoordenadas()
    {
        var response = await SendAsync(cluster.Api, HttpMethod.Post, Stations, await cluster.LoginAsync(), new
        {
            name = "PRUEBA", address = "CALLE NUEVA, 1", locality = "OVIEDO", postalCode = "33001", municipalityId = 3456,
            schedule = "L-D: 24H"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task BorrarMunicipioConEstaciones()
    {
        var response = await SendAsync(cluster.Api, HttpMethod.Delete, "/api/v1/municipalities/3456", await cluster.LoginAsync());

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Favoritas()
    {
        var user = await cluster.CreateUserAsync();
        var id = (await cluster.Api.GetFromJsonAsync<JsonElement>(Stations)).GetProperty("items")[0].GetProperty("id").GetInt32();

        Assert.Equal(HttpStatusCode.Created, (await SendAsync(cluster.Api, HttpMethod.Post, $"{Favourites}/{id}", user.Token)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(cluster.Api, HttpMethod.Post, $"{Favourites}/{id}", user.Token)).StatusCode);
        var list = await Json(await SendAsync(cluster.Api, HttpMethod.Get, Favourites, user.Token));
        Assert.Equal(1, list.GetProperty("totalItems").GetInt32());

        var deleted = await SendAsync(cluster.Api, HttpMethod.Delete, $"/api/v1/users/{user.Id}", await cluster.LoginAsync());

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(cluster.Api, HttpMethod.Get, Favourites, user.Token)).StatusCode);
    }

    [Fact]
    public async Task IdDeCorrelacionEnLosLogs()
    {
        var admin = await cluster.LoginAsync();
        var id = Guid.NewGuid().ToString("N");

        var response = await SendAsync(cluster.Api, HttpMethod.Post, "/api/v1/auth/login",
            body: new { email = AdminEmail, password = AdminPassword }, headers: ("X-Correlation-ID", id));
        Assert.Equal(id, response.Headers.GetValues("X-Correlation-ID").Single());

        await cluster.WaitForAsync(async () =>
        {
            var logs = await Json(await SendAsync(cluster.Api, HttpMethod.Get, "/api/v1/logs?limit=100", admin));
            var resources = logs.GetProperty("items").EnumerateArray()
                .Where(l => l.GetProperty("message").GetString()!.Contains(id))
                .Select(l => l.GetProperty("resource").GetString()).ToList();
            return resources.Contains("/api/v1/auth/login") && resources.Contains("/AuthService.svc");
        });
    }

    [Fact]
    public async Task EnvioDeLogs()
    {
        var entry = new { service = "pruebas", resource = "/x", method = "GET", message = "hola", level = "Information" };

        var anonymous = await cluster.Logging.PostAsJsonAsync("/api/logs", entry);
        var invalid = await SendAsync(cluster.Logging, HttpMethod.Post, "/api/logs", body: new { service = "pruebas", resource = "/x", method = "GET", message = "hola", level = "Otro" }, headers: ("X-Api-Key", "clave-api"));
        var accepted = await SendAsync(cluster.Logging, HttpMethod.Post, "/api/logs", body: entry, headers: ("X-Api-Key", "clave-api"));
        var read = await cluster.Logging.GetAsync("/api/logs");

        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal(HttpStatusCode.Created, accepted.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, read.StatusCode);
    }

    [Fact]
    public async Task WsdlYFaultsSoap()
    {
        var wsdl = await cluster.Auth.GetStringAsync("/AuthService.svc?singleWsdl");
        const string envelope = """
            <s:Envelope xmlns:s="http://schemas.xmlsoap.org/soap/envelope/">
              <s:Body>
                <ListUsers xmlns="http://miw.ws.trabajofinal/auth"><request/></ListUsers>
              </s:Body>
            </s:Envelope>
            """;
        var content = new StringContent(envelope, Encoding.UTF8, "text/xml");
        content.Headers.Add("SOAPAction", "\"http://miw.ws.trabajofinal/auth/AuthService/ListUsers\"");
        var fault = await cluster.Auth.PostAsync("/AuthService.svc", content);

        Assert.Contains("ValidateToken", wsdl);
        Assert.Contains("Unauthenticated", await fault.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("api")]
    [InlineData("logging")]
    public async Task SeguridadEnOpenApi(string service)
    {
        var client = service == "api" ? cluster.Api : cluster.Logging;

        var document = await client.GetFromJsonAsync<JsonElement>("/openapi/v1.json");

        Assert.True(document.GetProperty("components").GetProperty("securitySchemes").TryGetProperty("Bearer", out _));
    }
}
