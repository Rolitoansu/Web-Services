namespace Carburo.Data.Api.Services;

/// <summary>Hora oficial de Asturias (Europe/Madrid), para evaluar horarios de apertura.</summary>
public static class HoraPeninsular
{
    private static readonly TimeZoneInfo Zona = Buscar();

    public static DateTime Ahora(TimeProvider tiempo) => TimeZoneInfo.ConvertTime(tiempo.GetUtcNow(), Zona).DateTime;

    public static DateOnly Hoy(TimeProvider tiempo) => DateOnly.FromDateTime(Ahora(tiempo));

    private static TimeZoneInfo Buscar()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("Europe/Madrid"); }
        catch (TimeZoneNotFoundException) { return TimeZoneInfo.Utc; }
    }
}
