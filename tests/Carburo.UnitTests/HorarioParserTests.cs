using Carburo.Data.Api.Domain;

namespace Carburo.UnitTests;

public class HorarioParserTests
{
    // 2026-12-07 es lunes.
    private static DateTime Lunes(int h, int m = 0) => new(2026, 12, 7, h, m, 0);
    private static DateTime Sabado(int h, int m = 0) => new(2026, 12, 12, h, m, 0);
    private static DateTime Domingo(int h, int m = 0) => new(2026, 12, 13, h, m, 0);

    [Fact]
    public void Abierta24Horas() => Assert.True(HorarioParser.EstaAbierta("L-D: 24H", Lunes(3)));

    [Theory]
    [InlineData(5, 59, false)]
    [InlineData(6, 0, true)]
    [InlineData(21, 59, true)]
    [InlineData(22, 1, false)]
    public void RangoDeDiasConFranja(int h, int m, bool esperado) =>
        Assert.Equal(esperado, HorarioParser.EstaAbierta("L-V: 06:00-22:00", Lunes(h, m)));

    [Fact]
    public void FueraDeLosDiasIndicadosEstaCerrada() =>
        Assert.False(HorarioParser.EstaAbierta("L-V: 06:00-22:00", Sabado(12)));

    [Fact]
    public void VariosBloquesSeparadosPorPuntoYComa()
    {
        const string horario = "L-V: 06:00-22:00; S: 08:00-14:00";
        Assert.True(HorarioParser.EstaAbierta(horario, Sabado(9)));
        Assert.False(HorarioParser.EstaAbierta(horario, Sabado(15)));
        Assert.False(HorarioParser.EstaAbierta(horario, Domingo(9)));
    }

    [Fact]
    public void VariasFranjasConY()
    {
        const string horario = "L-S: 07:00-14:00 y 16:00-21:00";
        Assert.True(HorarioParser.EstaAbierta(horario, Lunes(8)));
        Assert.False(HorarioParser.EstaAbierta(horario, Lunes(15)));
        Assert.True(HorarioParser.EstaAbierta(horario, Lunes(17)));
    }

    [Fact]
    public void FranjaQueCruzaLaMedianoche()
    {
        Assert.True(HorarioParser.EstaAbierta("L-D: 22:00-06:00", Lunes(23)));
        Assert.True(HorarioParser.EstaAbierta("L-D: 22:00-06:00", Lunes(2)));
        Assert.False(HorarioParser.EstaAbierta("L-D: 22:00-06:00", Lunes(12)));
    }

    [Fact]
    public void Bloque24HSoloAfectaASusDias()
    {
        // En Carburo cualquier "24H" abría la estación toda la semana.
        const string horario = "L-V: 07:00-15:00; S-D: 24H";
        Assert.True(HorarioParser.EstaAbierta(horario, Domingo(3)));
        Assert.False(HorarioParser.EstaAbierta(horario, Lunes(3)));
    }

    [Fact]
    public void ListaDeDiasConComas() =>
        Assert.True(HorarioParser.EstaAbierta("L, X, V: 09:00-13:00", new DateTime(2026, 12, 9, 10, 0, 0)));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Consultar en la estación")]
    public void HorarioNoInterpretableDevuelveNull(string? horario) =>
        Assert.Null(HorarioParser.EstaAbierta(horario, Lunes(10)));
}
