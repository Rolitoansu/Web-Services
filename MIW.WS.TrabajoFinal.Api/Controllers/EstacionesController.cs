using MIW.WS.TrabajoFinal.Api.Data;
using MIW.WS.TrabajoFinal.Api.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MIW.WS.TrabajoFinal.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class EstacionesController : ControllerBase
    {
        private const int MaxPageSize = 100;
        private readonly DataContext _context;

        public EstacionesController(DataContext context)
        {
            _context = context;
        }

        // GET: api/Estaciones?municipioId=&q=&page=1&pageSize=20  (accesible sin autenticar)
        [HttpGet]
        [AllowAnonymous]
        public async Task<ActionResult<PagedResultDTO<EstacionDTO>>> GetEstaciones(
            [FromQuery] int? municipioId, [FromQuery] string? q,
            [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            if (page < 1 || pageSize < 1 || pageSize > MaxPageSize)
                return BadRequest(new { message = $"page debe ser >= 1 y pageSize estar entre 1 y {MaxPageSize}." });

            var query = _context.Estaciones.AsQueryable();
            if (municipioId.HasValue) query = query.Where(e => e.MunicipioId == municipioId);
            if (!string.IsNullOrWhiteSpace(q)) query = query.Where(e => e.Rotulo.Contains(q) || e.Direccion.Contains(q) || e.Localidad.Contains(q));

            var total = await query.CountAsync();
            var items = await query.OrderBy(e => e.Rotulo).ThenBy(e => e.EstacionDeServicioId)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .Select(e => new EstacionDTO(e.EstacionDeServicioId, e.ExtCode, e.Rotulo, e.Direccion, e.Localidad,
                    e.CodigoPostal, e.MunicipioId, e.Municipio.Nombre, e.Latitud, e.Longitud, e.Horario))
                .ToListAsync();

            return new PagedResultDTO<EstacionDTO>(items, page, pageSize, total, (int)Math.Ceiling(total / (double)pageSize));
        }

        // GET: api/Estaciones/5  (accesible sin autenticar; incluye los precios del último día)
        [HttpGet("{id}")]
        [AllowAnonymous]
        public async Task<ActionResult<DetailedEstacionDTO>> GetEstacion(int id)
        {
            var e = await _context.Estaciones.Include(x => x.Municipio).FirstOrDefaultAsync(x => x.EstacionDeServicioId == id);
            if (e == null)
            {
                return NotFound();
            }

            var ultimaFecha = await _context.Precios.Where(p => p.EstacionDeServicioId == id)
                .MaxAsync(p => (DateOnly?)p.Fecha);
            var precios = await _context.Precios
                .Where(p => p.EstacionDeServicioId == id && p.Fecha == ultimaFecha)
                .OrderBy(p => p.CombustibleId)
                .Select(p => new PrecioDTO(p.Combustible.Codigo, p.Precio, p.Fecha))
                .ToListAsync();

            return new DetailedEstacionDTO(e.EstacionDeServicioId, e.ExtCode, e.Rotulo, e.Direccion, e.Localidad, e.CodigoPostal,
                e.MunicipioId, e.Municipio.Nombre, e.Latitud, e.Longitud, e.Horario, e.Margen, e.Remision, e.TipoVenta,
                e.UltimaActualizacion, precios);
        }
    }
}
