using MIW.WS.TrabajoFinal.Api.Data;
using MIW.WS.TrabajoFinal.Api.DTOs;
using MIW.WS.TrabajoFinal.Api.Model;
using MIW.WS.TrabajoFinal.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MIW.WS.TrabajoFinal.Api.Controllers
{
    [Route("api/v1/gas-stations")]
    [ApiController]
    public class GasStationsController : ControllerBase
    {
        private readonly DataContext _context;

        public GasStationsController(DataContext context)
        {
            _context = context;
        }

        // GET: api/v1/gas-stations?page=1&limit=20&sort=name-asc&search=texto&municipalityId=5&fuelId=1
        // sort: name-asc | name-desc | price-asc | price-desc (price-* requiere fuelId)
        [HttpGet]
        [AllowAnonymous]
        public async Task<ActionResult<PagedResultDTO<GasStationDTO>>> GetGasStations(
            [FromQuery] string? search, [FromQuery] int? municipalityId, [FromQuery] int? fuelId,
            [FromQuery] string sort = "name-asc", [FromQuery] int page = 1, [FromQuery] int limit = 20)
        {
            if (page < 1 || limit < 1 || limit > PagedResultDTO<GasStationDTO>.MaxLimit)
                return BadRequest(new ProblemDetails { Title = "Paginación no válida", Detail = $"page >= 1 y limit entre 1 y {PagedResultDTO<GasStationDTO>.MaxLimit}." });
            if (sort.StartsWith("price-") && fuelId is null)
                return BadRequest(new ProblemDetails { Title = "Ordenación no válida", Detail = "Ordenar por precio requiere fuelId." });
            if (fuelId.HasValue && !await _context.Combustibles.AnyAsync(c => c.CombustibleId == fuelId))
                return BadRequest(new ProblemDetails { Title = "Filtro no válido", Detail = $"No existe el combustible {fuelId}." });

            var query = _context.Estaciones.AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(e => e.Rotulo.Contains(search) || e.Direccion.Contains(search) || e.Localidad.Contains(search));
            if (municipalityId.HasValue) query = query.Where(e => e.MunicipioId == municipalityId);
            if (fuelId.HasValue) query = query.Where(e => e.Precios.Any(p => p.CombustibleId == fuelId));

            // Precio vigente = el de la fecha más reciente para ese combustible
            var fid = fuelId ?? 0;
            var rows = query.Select(e => new
            {
                Station = e,
                MunicipalityName = e.Municipio.Nombre,
                Price = e.Precios.Where(p => p.CombustibleId == fid).OrderByDescending(p => p.Fecha).Select(p => (decimal?)p.Precio).FirstOrDefault()
            });

            rows = sort switch
            {
                "name-asc" => rows.OrderBy(r => r.Station.Rotulo).ThenBy(r => r.Station.EstacionDeServicioId),
                "name-desc" => rows.OrderByDescending(r => r.Station.Rotulo).ThenBy(r => r.Station.EstacionDeServicioId),
                "price-asc" => rows.OrderBy(r => r.Price).ThenBy(r => r.Station.EstacionDeServicioId),
                "price-desc" => rows.OrderByDescending(r => r.Price).ThenBy(r => r.Station.EstacionDeServicioId),
                _ => null!
            };
            if (rows is null)
                return BadRequest(new ProblemDetails { Title = "Ordenación no válida", Detail = "sort admite: name-asc, name-desc, price-asc, price-desc." });

            return await PagedResultDTO<GasStationDTO>.CreateAsync(rows.Select(r => new GasStationDTO(
                r.Station.EstacionDeServicioId, r.Station.Rotulo, r.Station.Direccion, r.Station.Localidad, r.Station.CodigoPostal,
                new MunicipalityRefDTO(r.Station.MunicipioId, r.MunicipalityName),
                r.Station.Latitud, r.Station.Longitud, r.Station.Horario,
                fuelId.HasValue ? r.Price : null)), page, limit);
        }

        // GET: api/v1/gas-stations/5  (incluye el precio vigente de cada combustible)
        [HttpGet("{id}")]
        [AllowAnonymous]
        public async Task<ActionResult<GasStationDetailDTO>> GetGasStation(int id)
        {
            var e = await _context.Estaciones.Include(x => x.Municipio).FirstOrDefaultAsync(x => x.EstacionDeServicioId == id);
            if (e is null) return NotFound();

            var prices = (await _context.Precios.Include(p => p.Combustible)
                    .Where(p => p.EstacionDeServicioId == id).ToListAsync())
                .GroupBy(p => p.CombustibleId)
                .Select(g => g.OrderByDescending(p => p.Fecha).First())
                .OrderBy(p => p.Combustible.Nombre)
                .Select(p => new GasStationPriceDTO(p.CombustibleId, p.Combustible.Codigo, p.Combustible.Nombre, p.Precio, p.Fecha))
                .ToList();

            return new GasStationDetailDTO(e.EstacionDeServicioId, e.ExtCode, e.Rotulo, e.Direccion, e.Localidad, e.CodigoPostal,
                new MunicipalityRefDTO(e.MunicipioId, e.Municipio.Nombre), e.Latitud, e.Longitud, e.Horario,
                e.Margen, e.Remision, e.TipoVenta, e.UltimaActualizacion, prices);
        }

        // POST: api/v1/gas-stations
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<GasStationDetailDTO>> PostGasStation(GasStationRequest request)
        {
            var error = await ValidarAsync(request);
            if (error is not null) return error;

            var estacion = new EstacionDeServicio();
            Aplicar(estacion, request);
            _context.Estaciones.Add(estacion);
            await _context.SaveChangesAsync();
            await LoggingService.LogInfo(HttpContext.Request, $"Estación {estacion.EstacionDeServicioId} creada por {User.Identity?.Name}");

            var created = await GetGasStation(estacion.EstacionDeServicioId);
            return CreatedAtAction(nameof(GetGasStation), new { id = estacion.EstacionDeServicioId }, created.Value);
        }

        // PUT: api/v1/gas-stations/5  (sustituye todos los datos de la estación)
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<GasStationDetailDTO>> PutGasStation(int id, GasStationRequest request)
        {
            var estacion = await _context.Estaciones.Include(e => e.Precios).FirstOrDefaultAsync(e => e.EstacionDeServicioId == id);
            if (estacion is null) return NotFound();

            var error = await ValidarAsync(request);
            if (error is not null) return error;

            Aplicar(estacion, request);
            await _context.SaveChangesAsync();
            await LoggingService.LogInfo(HttpContext.Request, $"Estación {id} actualizada por {User.Identity?.Name}");

            return await GetGasStation(id);
        }

        // DELETE: api/v1/gas-stations/5  (borra también su histórico de precios)
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteGasStation(int id)
        {
            var estacion = await _context.Estaciones.FindAsync(id);
            if (estacion is null) return NotFound();

            _context.Estaciones.Remove(estacion);
            await _context.SaveChangesAsync();
            await LoggingService.LogWarning(HttpContext.Request, $"Estación {id} eliminada por {User.Identity?.Name}");
            return NoContent();
        }

        private async Task<ActionResult?> ValidarAsync(GasStationRequest request)
        {
            if (!await _context.Municipios.AnyAsync(m => m.MunicipioId == request.MunicipalityId))
                return BadRequest(new ProblemDetails { Title = "Datos no válidos", Detail = $"No existe el municipio {request.MunicipalityId}." });

            var fuelIds = request.Prices?.Select(p => p.FuelId).Distinct().ToList() ?? [];
            if (request.Prices is not null && fuelIds.Count != request.Prices.Count)
                return BadRequest(new ProblemDetails { Title = "Datos no válidos", Detail = "Hay combustibles repetidos en prices." });
            var existentes = await _context.Combustibles.CountAsync(c => fuelIds.Contains(c.CombustibleId));
            if (existentes != fuelIds.Count)
                return BadRequest(new ProblemDetails { Title = "Datos no válidos", Detail = "Algún fuelId de prices no existe." });

            return null;
        }

        private static void Aplicar(EstacionDeServicio e, GasStationRequest r)
        {
            e.Rotulo = r.Name.Trim();
            e.Direccion = r.Address.Trim();
            e.Localidad = r.Locality.Trim();
            e.CodigoPostal = r.PostalCode;
            e.MunicipioId = r.MunicipalityId;
            e.Latitud = r.Latitude;
            e.Longitud = r.Longitude;
            e.Horario = r.Schedule.Trim();
            e.Margen = r.Margin ?? "N";
            e.Remision = r.Remission ?? "dm";
            e.TipoVenta = r.SaleType ?? "P";
            e.UltimaActualizacion = DateTime.Now;

            // Los precios enviados se registran con fecha de hoy (si ya hay uno de hoy, se sustituye).
            var hoy = DateOnly.FromDateTime(DateTime.Now);
            foreach (var p in r.Prices ?? [])
            {
                var existente = e.Precios.FirstOrDefault(x => x.CombustibleId == p.FuelId && x.Fecha == hoy);
                if (existente is not null) existente.Precio = Math.Round(p.Price, 3);
                else e.Precios.Add(new PrecioCombustible { CombustibleId = p.FuelId, Fecha = hoy, Precio = Math.Round(p.Price, 3) });
            }
        }
    }
}
