using System.Net;
using System.Net.Http.Json;
using Xunit;
using static IntegrationTests.Cluster;

namespace IntegrationTests;

public class FailureTests
{
    [Fact]
    public async Task AuthCaido()
    {
        var cluster = new Cluster();
        try
        {
            await cluster.InitializeAsync();
            var token = await cluster.LoginAsync();

            cluster.Stop("Auth");

            var login = await cluster.Api.PostAsJsonAsync("/api/v1/auth/login", new { email = AdminEmail, password = AdminPassword });
            var me = await SendAsync(cluster.Api, HttpMethod.Get, "/api/v1/users/me", token);
            var logs = await SendAsync(cluster.Logging, HttpMethod.Get, "/api/logs", token);
            var stations = await cluster.Api.GetAsync("/api/v1/gas-stations");

            Assert.Equal(HttpStatusCode.ServiceUnavailable, login.StatusCode);
            Assert.Equal(HttpStatusCode.ServiceUnavailable, me.StatusCode);
            Assert.Equal(HttpStatusCode.ServiceUnavailable, logs.StatusCode);
            Assert.Equal(HttpStatusCode.OK, stations.StatusCode);
        }
        finally
        {
            await cluster.DisposeAsync();
        }
    }

    [Fact]
    public async Task LoggingCaido()
    {
        var cluster = new Cluster();
        try
        {
            await cluster.InitializeAsync();
            cluster.Stop("Logging");

            var watch = System.Diagnostics.Stopwatch.StartNew();
            var token = await cluster.LoginAsync();
            var me = await SendAsync(cluster.Api, HttpMethod.Get, "/api/v1/users/me", token);

            Assert.Equal(HttpStatusCode.OK, me.StatusCode);
            Assert.True(watch.Elapsed < TimeSpan.FromSeconds(3), $"Ha tardado {watch.Elapsed}");
        }
        finally
        {
            await cluster.DisposeAsync();
        }
    }

    [Fact]
    public async Task CertificadoDistinto()
    {
        var cluster = new Cluster { AuthWithForeignCertificate = true };
        try
        {
            await cluster.InitializeAsync();

            var login = await cluster.Api.PostAsJsonAsync("/api/v1/auth/login", new { email = AdminEmail, password = AdminPassword });

            Assert.Equal(HttpStatusCode.ServiceUnavailable, login.StatusCode);
        }
        finally
        {
            await cluster.DisposeAsync();
        }
    }
}
