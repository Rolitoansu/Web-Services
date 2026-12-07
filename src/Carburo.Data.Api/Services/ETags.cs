namespace Carburo.Data.Api.Services;

/// <summary>ETags fuertes derivados del rowversion de SQL Server.</summary>
public static class ETags
{
    public static string Desde(byte[] rowVersion) => $"\"{Convert.ToBase64String(rowVersion)}\"";

    /// <summary>Comprueba una cabecera If-Match / If-None-Match (admite "*" y listas).</summary>
    public static bool Coincide(string? cabecera, string etag) =>
        !string.IsNullOrWhiteSpace(cabecera) &&
        cabecera.Split(',').Select(v => v.Trim()).Any(v => v == "*" || v == etag);
}
