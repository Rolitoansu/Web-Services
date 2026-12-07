using System.Text.RegularExpressions;

namespace Carburo.Shared.Correlation;

/// <summary>
/// Identificador de correlación de la operación en curso. Se propaga entre servicios
/// mediante la cabecera <see cref="HeaderName"/> (HTTP y metadatos gRPC) y se adjunta
/// a cada log, de modo que una petición se puede seguir de extremo a extremo.
/// </summary>
public static partial class CorrelationId
{
    public const string HeaderName = "X-Correlation-Id";

    private static readonly AsyncLocal<string?> CurrentValue = new();

    /// <summary>Id de la operación actual (fluye con el contexto asíncrono).</summary>
    public static string? Current
    {
        get => CurrentValue.Value;
        set => CurrentValue.Value = value;
    }

    public static string New() => Guid.NewGuid().ToString("N");

    /// <summary>Acepta solo ids "seguros" para evitar inyección en logs/cabeceras.</summary>
    public static bool IsValid(string? value) =>
        !string.IsNullOrWhiteSpace(value) && value.Length <= 64 && SafeChars().IsMatch(value);

    [GeneratedRegex("^[A-Za-z0-9._-]+$")]
    private static partial Regex SafeChars();
}
