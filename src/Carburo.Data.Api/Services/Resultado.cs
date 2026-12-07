namespace Carburo.Data.Api.Services;

public enum EstadoResultado { Ok, Creado, NoEncontrado, Conflicto, PrecondicionFallida, Invalido }

/// <summary>Resultado de una operación de escritura, que el controlador traduce a código HTTP.</summary>
public sealed record Resultado<T>(EstadoResultado Estado, T? Valor = default, string? Mensaje = null)
{
    public static Resultado<T> Ok(T valor) => new(EstadoResultado.Ok, valor);
    public static Resultado<T> Creado(T valor) => new(EstadoResultado.Creado, valor);
    public static Resultado<T> NoEncontrado(string mensaje) => new(EstadoResultado.NoEncontrado, default, mensaje);
    public static Resultado<T> Conflicto(string mensaje) => new(EstadoResultado.Conflicto, default, mensaje);
    public static Resultado<T> Invalido(string mensaje) => new(EstadoResultado.Invalido, default, mensaje);
    public static Resultado<T> PrecondicionFallida(string mensaje) => new(EstadoResultado.PrecondicionFallida, default, mensaje);
}
