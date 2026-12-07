using System.ComponentModel.DataAnnotations;
using Carburo.Data.Api.Dtos;
using Carburo.Shared.Pagination;

namespace Carburo.UnitTests;

public class EstacionesQueryTests
{
    private static List<ValidationResult> Validar(object o)
    {
        var resultados = new List<ValidationResult>();
        Validator.TryValidateObject(o, new ValidationContext(o), resultados, validateAllProperties: true);
        return resultados;
    }

    [Fact]
    public void ConsultaPorDefectoEsValida() => Assert.Empty(Validar(new EstacionesQuery()));

    [Fact]
    public void OrdenarPorPrecioRequiereCombustible() =>
        Assert.Contains(Validar(new EstacionesQuery { Sort = "-precio" }), r => r.MemberNames.Contains("Sort"));

    [Fact]
    public void OrdenarPorDistanciaRequierePosicion() =>
        Assert.NotEmpty(Validar(new EstacionesQuery { Sort = "distancia" }));

    [Fact]
    public void LatSinLonNoEsValido() => Assert.NotEmpty(Validar(new EstacionesQuery { Lat = 43.3 }));

    [Fact]
    public void OrdenDesconocidoNoEsValido() => Assert.NotEmpty(Validar(new EstacionesQuery { Sort = "nombre" }));

    [Fact]
    public void PageSizeMaximoEs100() => Assert.NotEmpty(Validar(new EstacionesQuery { PageSize = 500 }));

    [Fact]
    public void FiltroCompletoEsValido() => Assert.Empty(Validar(new EstacionesQuery
    {
        Combustible = "GOA", PrecioMax = 1.6m, Lat = 43.36, Lon = -5.84, RadioKm = 5, Sort = "-precio", Abierta = true
    }));

    [Theory]
    [InlineData(0, 20, 0)]
    [InlineData(20, 20, 1)]
    [InlineData(21, 20, 2)]
    public void TotalPages(long total, int pageSize, int esperado) =>
        Assert.Equal(esperado, new PagedResponse<int>([], 1, pageSize, total).TotalPages);
}
