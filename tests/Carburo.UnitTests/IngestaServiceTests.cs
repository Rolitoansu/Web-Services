using Carburo.Contracts.Ingesta.V1;
using Carburo.Data.Api.Infrastructure;
using Carburo.Data.Api.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Carburo.UnitTests;

public class IngestaServiceTests
{
    private static readonly DateOnly Hoy = new(2026, 12, 7);

    private static DataDbContext NuevaBd()
    {
        var options = new DbContextOptionsBuilder<DataDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new DataDbContext(options);
        db.Database.EnsureCreated(); // siembra el catálogo de combustibles
        return db;
    }

    private static IngestaService Servicio(DataDbContext db) =>
        new(db, TimeProvider.System, NullLogger<IngestaService>.Instance);

    private static Estacion Estacion(int extCode, decimal precioGoa, string rotulo = "REPSOL") => new()
    {
        ExtCode = extCode, Rotulo = rotulo, Horario = "L-D: 24H", Direccion = "C/ Uría 1", Localidad = "Oviedo",
        CodigoPostal = "33001", MunicipioId = 3456, MunicipioNombre = "Oviedo", Latitud = 43.36, Longitud = -5.84,
        Margen = "D", Remision = "dm", TipoVenta = "P",
        Precios = { new CombustiblePrecio { CombustibleCodigo = "GOA", Precio = (double)precioGoa } }
    };

    [Fact]
    public async Task PrimeraIngestaCreaEstacionesMunicipiosYPrecios()
    {
        await using var db = NuevaBd();
        var r = await Servicio(db).UpsertAsync(Hoy, [Estacion(1, 1.459m), Estacion(2, 1.499m)], default);

        Assert.Equal(2, r.Creadas);
        Assert.Equal(2, r.PreciosGuardados);
        Assert.Equal(1, await db.Municipios.CountAsync());
        Assert.Equal(2, await db.CombustiblesDisponibles.CountAsync());
    }

    [Fact]
    public async Task EsIdempotente()
    {
        await using var db = NuevaBd();
        var servicio = Servicio(db);
        await servicio.UpsertAsync(Hoy, [Estacion(1, 1.459m)], default);

        var segunda = await servicio.UpsertAsync(Hoy, [Estacion(1, 1.459m)], default);

        Assert.Equal(0, segunda.Creadas);
        Assert.Equal(0, segunda.Actualizadas);
        Assert.Equal(0, segunda.PreciosGuardados);
        Assert.Equal(1, await db.Precios.CountAsync());
    }

    [Fact]
    public async Task ActualizaDatosYPrecioVigente()
    {
        await using var db = NuevaBd();
        var servicio = Servicio(db);
        await servicio.UpsertAsync(Hoy, [Estacion(1, 1.459m)], default);

        var r = await servicio.UpsertAsync(Hoy.AddDays(1), [Estacion(1, 1.399m, rotulo: "CEPSA")], default);

        Assert.Equal(1, r.Actualizadas);
        var e = await db.Estaciones.Include(x => x.CombustiblesDisponibles).SingleAsync();
        Assert.Equal("CEPSA", e.Rotulo);
        Assert.Equal(1.399m, e.CombustiblesDisponibles.Single().PrecioActual);
        Assert.Equal(2, await db.Precios.CountAsync()); // histórico de ambos días
    }

    [Fact]
    public async Task UnLoteHistoricoNoPisaLosDatosVigentes()
    {
        await using var db = NuevaBd();
        var servicio = Servicio(db);
        await servicio.UpsertAsync(Hoy, [Estacion(1, 1.459m)], default);

        await servicio.UpsertAsync(Hoy.AddDays(-3), [Estacion(1, 1.600m, rotulo: "ANTIGUO")], default);

        var e = await db.Estaciones.Include(x => x.CombustiblesDisponibles).SingleAsync();
        Assert.Equal("REPSOL", e.Rotulo);
        Assert.Equal(1.459m, e.CombustiblesDisponibles.Single().PrecioActual);
        Assert.Equal(2, await db.Precios.CountAsync());
    }

    [Fact]
    public async Task IgnoraCombustiblesDesconocidos()
    {
        await using var db = NuevaBd();
        var estacion = Estacion(1, 1.459m);
        estacion.Precios.Add(new CombustiblePrecio { CombustibleCodigo = "XYZ", Precio = 1 });

        var r = await Servicio(db).UpsertAsync(Hoy, [estacion], default);

        Assert.Contains("XYZ", r.CombustiblesDesconocidos);
        Assert.Equal(1, r.PreciosGuardados);
    }

    [Fact]
    public async Task RetiraLosCombustiblesQueYaNoSeVenden()
    {
        await using var db = NuevaBd();
        var servicio = Servicio(db);
        var conDos = Estacion(1, 1.459m);
        conDos.Precios.Add(new CombustiblePrecio { CombustibleCodigo = "G95E5", Precio = 1.529 });
        await servicio.UpsertAsync(Hoy, [conDos], default);

        await servicio.UpsertAsync(Hoy, [Estacion(1, 1.459m)], default);

        Assert.Equal(1, await db.CombustiblesDisponibles.CountAsync());
    }
}
