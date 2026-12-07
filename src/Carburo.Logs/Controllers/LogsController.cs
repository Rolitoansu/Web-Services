using Carburo.Logs.Dtos;
using Carburo.Logs.Services;
using Carburo.Shared.Contracts;
using Carburo.Shared.Pagination;
using Carburo.Shared.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Carburo.Logs.Controllers;

/// <summary>Registro centralizado de logs de todos los microservicios.</summary>
[ApiController]
[Route("api/v1/logs")]
[Produces("application/json")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public sealed class LogsController(LogsService logs) : ControllerBase
{
    public const int MaxLote = 1000;

    /// <summary>Recibe un lote de logs de otro microservicio (autenticación por API key).</summary>
    [HttpPost]
    [Authorize(Policy = CarburoPolicies.ServiceOnly)]
    [Consumes("application/json")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Recibir([FromBody] List<LogEntryDto> lote, CancellationToken ct)
    {
        if (lote.Count == 0 || lote.Count > MaxLote)
        {
            ModelState.AddModelError(nameof(lote), $"El lote debe tener entre 1 y {MaxLote} entradas.");
            return ValidationProblem(ModelState);
        }

        await logs.GuardarAsync(lote, User.Identity?.Name, ct);
        return Accepted();
    }

    /// <summary>Consulta logs con filtros y paginación (solo admin).</summary>
    [HttpGet]
    [Authorize(Policy = CarburoPolicies.AdminOnly)]
    [ProducesResponseType<PagedResponse<LogEntryResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResponse<LogEntryResponse>>> Buscar([FromQuery] LogsQuery query, CancellationToken ct)
    {
        var pagina = await logs.BuscarAsync(query, ct);
        Response.AddPaginationHeaders(pagina);
        return Ok(pagina);
    }

    /// <summary>Una entrada de log (solo admin).</summary>
    [HttpGet("{id:long}")]
    [Authorize(Policy = CarburoPolicies.AdminOnly)]
    [ProducesResponseType<LogEntryResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LogEntryResponse>> Obtener(long id, CancellationToken ct) =>
        await logs.ObtenerAsync(id, ct) is { } l
            ? Ok(l)
            : Problem($"No existe el log {id}.", statusCode: StatusCodes.Status404NotFound, title: "Recurso no encontrado");

    /// <summary>Número de logs por servicio y nivel en un intervalo (por defecto, últimas 24 h). Solo admin.</summary>
    [HttpGet("resumen")]
    [Authorize(Policy = CarburoPolicies.AdminOnly)]
    [ProducesResponseType<IReadOnlyList<ResumenLogsDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ResumenLogsDto>>> Resumen([FromQuery] ResumenQuery query, CancellationToken ct) =>
        Ok(await logs.ResumenAsync(query, ct));
}
