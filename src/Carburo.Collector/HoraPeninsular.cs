namespace Carburo.Collector;

internal static class HoraPeninsular
{
    private static readonly TimeZoneInfo Zona = Buscar();

    public static DateOnly Hoy(TimeProvider tiempo) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(tiempo.GetUtcNow(), Zona).DateTime);

    private static TimeZoneInfo Buscar()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("Europe/Madrid"); }
        catch (TimeZoneNotFoundException) { return TimeZoneInfo.Utc; }
    }
}
