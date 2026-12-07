using MIW.WS.TrabajoFinal.Api.Data;
using MIW.WS.TrabajoFinal.Api.DTOs;
using MIW.WS.TrabajoFinal.Api.Model;
using MIW.WS.TrabajoFinal.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MIW.WS.TrabajoFinal.Api.Controllers
{
    [Route("api/v1/municipalities")]
    [ApiController]
    public class MunicipalitiesController : ControllerBase
    {
        private readonly DataContext _context;

        public MunicipalitiesController(DataContext context)
        {
            _context = context;
        }

        // GET: api/v1/municipalities?page=1&limit=20&sort=name-asc&search=texto
        [HttpGet]
        [AllowAnonymous]
        public async Task<ActionResult<PagedResultDTO<MunicipalityDTO>>> GetMunicipalities(
            [FromQuery] string? search, [FromQuery] string sort = "name-asc",
            [FromQuery] int page = 1, [FromQuery] int limit = 20)
        {
            if (page < 1 || limit < 1 || limit > PagedResultDTO<MunicipalityDTO>.MaxLimit)
                return BadRequest(new ProblemDetails { Title = "Paginación no válida", Detail = $"page >= 1 y limit entre 1 y {PagedResultDTO<MunicipalityDTO>.MaxLimit}." });

            var query = _context.Municipios.AsQueryable();
            if (!string.IsNullOrWhiteSpace(search)) query = query.Where(m => m.Nombre.Contains(search));

            query = sort switch
            {
                "name-asc" => query.OrderBy(m => m.Nombre).ThenBy(m => m.MunicipioId),
                "name-desc" => query.OrderByDescending(m => m.Nombre).ThenBy(m => m.MunicipioId),
                _ => null!
            };
            if (query is null)
                return BadRequest(new ProblemDetails { Title = "Ordenación no válida", Detail = "sort admite: name-asc, name-desc." });

            return await PagedResultDTO<MunicipalityDTO>.CreateAsync(
                query.Select(m => new MunicipalityDTO(m.MunicipioId, m.Nombre, m.Estaciones.Count)), page, limit);
        }

        // GET: api/v1/municipalities/5
        [HttpGet("{id}")]
        [AllowAnonymous]
        public async Task<ActionResult<MunicipalityDTO>> GetMunicipality(int id)
        {
            var municipality = await _context.Municipios.Where(m => m.MunicipioId == id)
                .Select(m => new MunicipalityDTO(m.MunicipioId, m.Nombre, m.Estaciones.Count))
                .FirstOrDefaultAsync();
            return municipality is null ? NotFound() : municipality;
        }

        // POST: api/v1/municipalities
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<MunicipalityDTO>> PostMunicipality(MunicipalityCreateRequest request)
        {
            var id = request.Id ?? (await _context.Municipios.MaxAsync(m => (int?)m.MunicipioId) ?? 0) + 1;
            if (await _context.Municipios.AnyAsync(m => m.MunicipioId == id))
                return Conflict(new ProblemDetails { Title = "Conflicto", Detail = $"Ya existe el municipio {id}." });

            var municipio = new Municipio { MunicipioId = id, Nombre = request.Name.Trim() };
            _context.Municipios.Add(municipio);
            await _context.SaveChangesAsync();
            await LoggingService.LogInfo(HttpContext.Request, $"Municipio {id} creado por {User.Identity?.Name}");

            return CreatedAtAction(nameof(GetMunicipality), new { id }, new MunicipalityDTO(id, municipio.Nombre, 0));
        }

        // PATCH: api/v1/municipalities/5
        [HttpPatch("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<MunicipalityDTO>> PatchMunicipality(int id, MunicipalityPatchRequest request)
        {
            var municipio = await _context.Municipios.FindAsync(id);
            if (municipio is null) return NotFound();

            if (request.Name is not null) municipio.Nombre = request.Name.Trim();
            await _context.SaveChangesAsync();
            await LoggingService.LogInfo(HttpContext.Request, $"Municipio {id} editado por {User.Identity?.Name}");

            return await GetMunicipality(id);
        }

        // DELETE: api/v1/municipalities/5
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteMunicipality(int id)
        {
            var municipio = await _context.Municipios.FindAsync(id);
            if (municipio is null) return NotFound();

            if (await _context.Estaciones.AnyAsync(e => e.MunicipioId == id))
                return Conflict(new ProblemDetails { Title = "Conflicto", Detail = "El municipio tiene estaciones: elimínalas o muévelas antes." });

            _context.Municipios.Remove(municipio);
            await _context.SaveChangesAsync();
            await LoggingService.LogWarning(HttpContext.Request, $"Municipio {id} eliminado por {User.Identity?.Name}");
            return NoContent();
        }
    }
}
