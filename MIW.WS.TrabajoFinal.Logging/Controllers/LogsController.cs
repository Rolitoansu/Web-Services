using MIW.WS.TrabajoFinal.Logging.Data;
using MIW.WS.TrabajoFinal.Logging.DTOs;
using MIW.WS.TrabajoFinal.Logging.Model;
using MIW.WS.TrabajoFinal.Logging.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MIW.WS.TrabajoFinal.Logging.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class LogsController : ControllerBase
    {
        private const int MaxPageSize = 100;
        private readonly DataContext _context;
        private readonly ApiKeyService _apiKeyService;

        public LogsController(DataContext context, ApiKeyService apiKeyService)
        {
            _context = context;
            _apiKeyService = apiKeyService;
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<PagedResultDTO<Log>>> GetLogs(
            [FromQuery] string? service, [FromQuery] string? level,
            [FromQuery] DateTime? from, [FromQuery] DateTime? to,
            [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            if (page < 1 || pageSize < 1 || pageSize > MaxPageSize)
                return Problem(detail: $"page debe ser >= 1 y pageSize estar entre 1 y {MaxPageSize}.", statusCode: StatusCodes.Status400BadRequest);

            var query = _context.Logs.AsQueryable();
            if (!string.IsNullOrWhiteSpace(service)) query = query.Where(l => l.Service.Contains(service));
            if (!string.IsNullOrWhiteSpace(level)) query = query.Where(l => l.Level == level);
            if (from.HasValue) query = query.Where(l => l.Date >= from);
            if (to.HasValue) query = query.Where(l => l.Date <= to);

            var total = await query.CountAsync();
            var items = await query.OrderByDescending(l => l.Date).ThenByDescending(l => l.Id)
                .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

            return new PagedResultDTO<Log>(items, page, pageSize, total, (int)Math.Ceiling(total / (double)pageSize));
        }

        [HttpGet("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<Log>> GetLog(long id)
        {
            var log = await _context.Logs.FindAsync(id);
            if (log == null)
            {
                return NotFound();
            }
            return log;
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<ActionResult<Log>> PostLog(LogRequest request)
        {
            if (_apiKeyService.Validate(Request.Headers[ApiKeyService.HeaderName]) is null)
                return Unauthorized(new ProblemDetails { Title = "No autorizado", Detail = $"Cabecera {ApiKeyService.HeaderName} ausente o no válida." });

            var log = new Log
            {
                Service = request.Service, Resource = request.Resource, Method = request.Method,
                Message = request.Message, Level = request.Level
            };
            _context.Logs.Add(log);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetLog), new { id = log.Id }, log);
        }
    }
}
