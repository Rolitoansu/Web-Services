using MIW.WS.TrabajoFinal.Api.Data;
using MIW.WS.TrabajoFinal.Api.DTOs;
using MIW.WS.TrabajoFinal.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MIW.WS.TrabajoFinal.Api.Controllers
{
    [Route("api/v1/fuels")]
    [ApiController]
    public class FuelsController : ControllerBase
    {
        private readonly DataContext _context;

        public FuelsController(DataContext context)
        {
            _context = context;
        }

        // GET: api/v1/fuels?page=1&limit=20&sort=name-asc
        [HttpGet]
        [AllowAnonymous]
        public async Task<ActionResult<PagedResultDTO<FuelDTO>>> GetFuels(
            [FromQuery] string sort = "name-asc", [FromQuery] int page = 1, [FromQuery] int limit = 20)
        {
            if (page < 1 || limit < 1 || limit > PagedResultDTO<FuelDTO>.MaxLimit)
                return BadRequest(new ProblemDetails { Title = "Paginación no válida", Detail = $"page >= 1 y limit entre 1 y {PagedResultDTO<FuelDTO>.MaxLimit}." });

            var query = _context.Combustibles.AsQueryable();
            query = sort switch
            {
                "name-asc" => query.OrderBy(c => c.Nombre).ThenBy(c => c.CombustibleId),
                "name-desc" => query.OrderByDescending(c => c.Nombre).ThenBy(c => c.CombustibleId),
                _ => null!
            };
            if (query is null)
                return BadRequest(new ProblemDetails { Title = "Ordenación no válida", Detail = "sort admite: name-asc, name-desc." });

            return await PagedResultDTO<FuelDTO>.CreateAsync(
                query.Select(c => new FuelDTO(c.CombustibleId, c.Codigo, c.Nombre)), page, limit);
        }

        // GET: api/v1/fuels/5
        [HttpGet("{id}")]
        [AllowAnonymous]
        public async Task<ActionResult<FuelDTO>> GetFuel(int id)
        {
            var c = await _context.Combustibles.FindAsync(id);
            return c is null ? NotFound() : new FuelDTO(c.CombustibleId, c.Codigo, c.Nombre);
        }

        // PATCH: api/v1/fuels/5
        [HttpPatch("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<FuelDTO>> PatchFuel(int id, FuelPatchRequest request)
        {
            var c = await _context.Combustibles.FindAsync(id);
            if (c is null) return NotFound();

            if (request.Code is not null)
            {
                var code = request.Code.Trim().ToUpperInvariant();
                if (await _context.Combustibles.AnyAsync(x => x.Codigo == code && x.CombustibleId != id))
                    return Conflict(new ProblemDetails { Title = "Conflicto", Detail = $"Ya existe un combustible con código {code}." });
                c.Codigo = code;
            }
            if (request.Name is not null) c.Nombre = request.Name.Trim();

            await _context.SaveChangesAsync();
            await LoggingService.LogInfo(HttpContext.Request, $"Combustible {id} editado por {User.Identity?.Name}");
            return new FuelDTO(c.CombustibleId, c.Codigo, c.Nombre);
        }

        // DELETE: api/v1/fuels/5
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteFuel(int id)
        {
            var c = await _context.Combustibles.FindAsync(id);
            if (c is null) return NotFound();

            if (await _context.Precios.AnyAsync(p => p.CombustibleId == id))
                return Conflict(new ProblemDetails { Title = "Conflicto", Detail = "Hay precios registrados de este combustible." });

            _context.Combustibles.Remove(c);
            await _context.SaveChangesAsync();
            await LoggingService.LogWarning(HttpContext.Request, $"Combustible {id} eliminado por {User.Identity?.Name}");
            return NoContent();
        }
    }
}
