using Carburo.Collector.Mitma;

namespace Carburo.UnitTests;

public class MitmaParserTests
{
    private const string Respuesta = """
    {
      "Fecha": "07/12/2026 10:30:21",
      "ListaEESSPrecio": [
        {
          "C.P.": "33001", "Dirección": "CALLE URÍA, 1", "Horario": "L-D: 24H",
          "Latitud": "43,362222", "Localidad": "OVIEDO", "Longitud (WGS84)": "-5,849444",
          "Margen": "D", "Municipio": "Oviedo", "Provincia": "ASTURIAS", "Remisión": "dm",
          "Rótulo": "REPSOL", "Tipo Venta": "P", "% BioEtanol": "0,0", "% Éster metílico": "5,1",
          "IDEESS": "1234", "IDMunicipio": "3456", "IDProvincia": "33", "IDCCAA": "03",
          "Precio Gasoleo A": "1,459", "Precio Gasolina 95 E5": "1,529", "Precio Gasolina 98 E5": "",
          "Precio Combustible Futurista": "9,999"
        },
        { "IDEESS": "no-numérico", "IDMunicipio": "1", "Latitud": "43,0", "Longitud (WGS84)": "-5,0" }
      ],
      "Nota": "Archivo de todos los productos en las estaciones de servicio.",
      "ResultadoConsulta": "OK"
    }
    """;

    [Fact]
    public void ParseaEstacionesPreciosYFecha()
    {
        var lote = MitmaParser.Parse(Respuesta, new DateOnly(2000, 1, 1));

        Assert.Equal(new DateOnly(2026, 12, 7), lote.Fecha);
        var e = Assert.Single(lote.Estaciones); // la de IDEESS no numérico se descarta
        Assert.Equal(1234, e.ExtCode);
        Assert.Equal("REPSOL", e.Rotulo);
        Assert.Equal("CALLE URÍA, 1", e.Direccion);
        Assert.Equal(3456, e.MunicipioId);
        Assert.Equal(43.362222, e.Latitud, 6);
        Assert.Equal(-5.849444, e.Longitud, 6);
        Assert.Equal(5.1, e.PorcentajeEsterMetilico, 3);

        Assert.Equal(2, e.Precios.Count); // el vacío no cuenta
        Assert.Contains(e.Precios, p => p.CombustibleCodigo == "GOA" && Math.Abs(p.Precio - 1.459) < 1e-9);
        Assert.Contains(e.Precios, p => p.CombustibleCodigo == "G95E5");
        Assert.Contains("Precio Combustible Futurista", lote.CamposDesconocidos);
    }

    [Fact]
    public void ResultadoDistintoDeOkLanzaExcepcion() =>
        Assert.Throws<MitmaException>(() =>
            MitmaParser.Parse("""{ "ResultadoConsulta": "ERROR", "ListaEESSPrecio": [] }""", default));

    [Theory]
    [InlineData("1,459", 1.459)]
    [InlineData(" 0,0 ", 0)]
    public void NumerosConComaDecimal(string texto, double esperado) =>
        Assert.Equal((decimal)esperado, MitmaParser.Numero(texto));

    [Fact]
    public void CadenaVaciaEsNull() => Assert.Null(MitmaParser.Numero(""));
}
