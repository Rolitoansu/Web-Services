using MIW.WS.TrabajoFinal.Api.Controllers;
using MIW.WS.TrabajoFinal.Api.Data;
using MIW.WS.TrabajoFinal.Api.Model;
using MIW.WS.TrabajoFinal.Api.Services;
using Microsoft.EntityFrameworkCore;

// SQLite real en memoria: comprueba la traducción SQL, no una colección que ya está en memoria.
await using var database = new DataContext(new DbContextOptionsBuilder<DataContext>()
    .UseSqlite("Data Source=:memory:").Options);
await database.Database.OpenConnectionAsync();
await database.Database.EnsureCreatedAsync();
database.Municipios.AddRange(
    new Municipio { MunicipioId = 1, Nombre = "Oviedo" },
    new Municipio { MunicipioId = 2, Nombre = "Gijón" });
database.Estaciones.AddRange(
    new EstacionDeServicio { EstacionDeServicioId = 1, Rotulo = "REPSOL", Direccion = "CALLE URÍA, 1", Localidad = "OVIEDO", CodigoPostal = "33001", MunicipioId = 1 },
    new EstacionDeServicio { EstacionDeServicioId = 2, Rotulo = "CEPSA", Direccion = "AVENIDA CONSTITUCIÓN", Localidad = "GIJÓN", CodigoPostal = "33201", MunicipioId = 2 },
    new EstacionDeServicio { EstacionDeServicioId = 3, Rotulo = "PEÑA", Direccion = "CARRETERA AS-17", Localidad = "COLLOTO", CodigoPostal = "33010", MunicipioId = 1 });
database.Precios.AddRange(
    new PrecioCombustible { EstacionDeServicioId = 1, CombustibleId = 1, Fecha = new DateOnly(2026, 12, 10), Precio = 1.599m },
    new PrecioCombustible { EstacionDeServicioId = 3, CombustibleId = 1, Fecha = new DateOnly(2026, 12, 10), Precio = 1.499m });
await database.SaveChangesAsync();

var cases = new (string Search, int[] Ids)[]
{
    ("Oviedo", [1, 3]), ("oviedo", [1, 3]), ("OVIEDO", [1, 3]),
    ("gijon", [2]), ("Gijón", [2]), ("  Gijón  ", [2]),
    ("uria", [1]), ("URÍA", [1]), ("constitucion", [2]),
    ("33201", [2]), ("repsol", [1]), ("colloto", [3]),
    ("pena", [3]), ("Repsol   Oviedo", [1]), ("33001 uria", [1]),
    ("no existe", []), ("   ", [1, 2, 3])
};
foreach (var (search, expected) in cases)
{
    var actual = await database.Estaciones.Search(search)
        .OrderBy(station => station.EstacionDeServicioId)
        .Select(station => station.EstacionDeServicioId).ToArrayAsync();
    if (!actual.SequenceEqual(expected)) throw new Exception($"Búsqueda incorrecta: {search}");
}

// La búsqueda se combina con los filtros y se pagina después de ordenar por el precio vigente.
var controller = new GasStationsController(database);
var response = await controller.GetGasStations("oviedo", 1, 1, "price-asc", 2, 1);
var page = response.Value ?? throw new Exception("El controlador no devolvió resultados.");
if (page.TotalItems != 2 || page.TotalPages != 2 || page.Items.Single().Id != 1)
    throw new Exception("La búsqueda no respeta filtros, ordenación o paginación.");

// La misma expresión debe poder traducirse para el despliegue con SQL Server, sin abrir una conexión.
await using var sqlServer = new DataContext(new DbContextOptionsBuilder<DataContext>()
    .UseSqlServer("Server=localhost;Database=SearchChecks;Integrated Security=true;TrustServerCertificate=true").Options);
_ = sqlServer.Estaciones.Search("gijon repsol").ToQueryString();
Console.WriteLine($"Correcto: {cases.Length} búsquedas, filtros con paginación y traducción a SQL Server.");
