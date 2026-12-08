using MIW.WS.TrabajoFinal.Api.DTOs;
using MIW.WS.TrabajoFinal.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MIW.WS.TrabajoFinal.Api.Controllers
{
    [Route("api/v1/logs")]
    [Authorize(Roles = "Admin")]
    public class LogsController : ApiControllerBase
    {
        private readonly LogsService _logsService;

        public LogsController(LogsService logsService)
        {
            _logsService = logsService;
        }

        // GET: api/v1/logs?page=1&limit=20&service=&level=&from=&to=
        [HttpGet]
        public async Task<ActionResult<PagedResultDTO<LogDTO>>> GetLogs(
            [FromQuery] string? service, [FromQuery] string? level,
            [FromQuery] DateTime? from, [FromQuery] DateTime? to,
            [FromQuery] int page = 1, [FromQuery] int limit = 20)
        {
            if (page < 1 || limit < 1 || limit > PagedResultDTO<LogDTO>.MaxLimit)
                return BadRequest(new ProblemDetails { Title = "Paginación no válida", Detail = $"page >= 1 y limit entre 1 y {PagedResultDTO<LogDTO>.MaxLimit}." });

            var result = await _logsService.GetLogsAsync(CurrentToken!, service, level, from, to, page, limit);
            if (result is null)
                return Problem(detail: "El servicio de logs no está disponible.", statusCode: StatusCodes.Status503ServiceUnavailable);

            return result;
        }
    }
}
