using MIW.WS.TrabajoFinal.Api.Data;
using MIW.WS.TrabajoFinal.Api.DTOs;
using MIW.WS.TrabajoFinal.Api.Model;
using MIW.WS.TrabajoFinal.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MIW.WS.TrabajoFinal.Api.Controllers
{
    /// <summary>Estaciones favoritas del usuario autenticado (rol User o Admin).</summary>
    [Route("api/v1/users/favourites/gas-stations")]
    [Authorize]
    public class FavouritesController : ApiControllerBase
    {
        private readonly DataContext _context;

        public FavouritesController(DataContext context)
        {
            _context = context;
        }

        // GET: api/v1/users/favourites/gas-stations?page=1&limit=20&sort=name-asc
        // sort: name-asc | name-desc | added-asc | added-desc
        [HttpGet]
        public async Task<ActionResult<PagedResultDTO<FavouriteGasStationDTO>>> GetFavourites(
            [FromQuery] string sort = "name-asc", [FromQuery] int page = 1, [FromQuery] int limit = 20)
        {
            if (CurrentUserId is not long userId) return Unauthorized();
            if (page < 1 || limit < 1 || limit > PagedResultDTO<FavouriteGasStationDTO>.MaxLimit)
                return BadRequest(new ProblemDetails { Title = "Paginación no válida", Detail = $"page >= 1 y limit entre 1 y {PagedResultDTO<FavouriteGasStationDTO>.MaxLimit}." });

            var query = _context.Favoritos.Where(f => f.UserId == userId);
            query = sort switch
            {
                "name-asc" => query.OrderBy(f => f.EstacionDeServicio.Rotulo).ThenBy(f => f.EstacionDeServicioId),
                "name-desc" => query.OrderByDescending(f => f.EstacionDeServicio.Rotulo).ThenBy(f => f.EstacionDeServicioId),
                "added-asc" => query.OrderBy(f => f.FechaAlta).ThenBy(f => f.EstacionDeServicioId),
                "added-desc" => query.OrderByDescending(f => f.FechaAlta).ThenBy(f => f.EstacionDeServicioId),
                _ => null!
            };
            if (query is null)
                return BadRequest(new ProblemDetails { Title = "Ordenación no válida", Detail = "sort admite: name-asc, name-desc, added-asc, added-desc." });

            return await PagedResultDTO<FavouriteGasStationDTO>.CreateAsync(query.Select(f => new FavouriteGasStationDTO(
                new GasStationDTO(f.EstacionDeServicio.EstacionDeServicioId, f.EstacionDeServicio.Rotulo, f.EstacionDeServicio.Direccion,
                    f.EstacionDeServicio.Localidad, f.EstacionDeServicio.CodigoPostal,
                    new MunicipalityRefDTO(f.EstacionDeServicio.MunicipioId, f.EstacionDeServicio.Municipio.Nombre),
                    f.EstacionDeServicio.Latitud, f.EstacionDeServicio.Longitud, f.EstacionDeServicio.Horario, null),
                f.FechaAlta)), page, limit);
        }

        // POST: api/v1/users/favourites/gas-stations/5
        // Idempotente: 201 si se añade, 200 si ya era favorita, 404 si la estación no existe.
        [HttpPost("{gasStationId}")]
        public async Task<IActionResult> AddFavourite(int gasStationId)
        {
            if (CurrentUserId is not long userId) return Unauthorized();
            if (!await _context.Estaciones.AnyAsync(e => e.EstacionDeServicioId == gasStationId))
                return NotFound(new ProblemDetails { Title = "No encontrada", Detail = $"No existe la estación {gasStationId}." });

            if (await _context.Favoritos.AnyAsync(f => f.UserId == userId && f.EstacionDeServicioId == gasStationId))
                return Ok();

            _context.Favoritos.Add(new Favorito { UserId = userId, EstacionDeServicioId = gasStationId });
            await _context.SaveChangesAsync();
            await LoggingService.LogInfo(HttpContext.Request, $"Usuario {userId} añade la estación {gasStationId} a favoritos");

            return Created($"/api/v1/gas-stations/{gasStationId}", null);
        }

        // DELETE: api/v1/users/favourites/gas-stations/5
        [HttpDelete("{gasStationId}")]
        public async Task<IActionResult> RemoveFavourite(int gasStationId)
        {
            if (CurrentUserId is not long userId) return Unauthorized();

            var favorito = await _context.Favoritos.FindAsync(userId, gasStationId);
            if (favorito is null)
                return NotFound(new ProblemDetails { Title = "No encontrada", Detail = $"La estación {gasStationId} no está en tus favoritas." });

            _context.Favoritos.Remove(favorito);
            await _context.SaveChangesAsync();
            await LoggingService.LogInfo(HttpContext.Request, $"Usuario {userId} quita la estación {gasStationId} de favoritos");
            return NoContent();
        }
    }
}
