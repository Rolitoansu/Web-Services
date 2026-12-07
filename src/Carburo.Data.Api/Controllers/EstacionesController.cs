using Carburo.Data.Api.Domain;
using Carburo.Data.Api.Dtos;
using Carburo.Data.Api.Services;
using Carburo.Shared.Pagination;
using Carburo.Shared.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;

namespace Carburo.Data.Api.Controllers;

/// <summary>Estaciones de servicio de Asturias.</summary>
[Route("api/v1/estaciones")]
public sealed class EstacionesController(EstacionesService estaciones) : ApiControllerBase
{
    /// <summary>Lista estaciones con filtros, ordenación y paginación.</summary>
    /// <remarks>
    /// Ejemplo: <c>GET /api/v1/estaciones?combustible=GOA&amp;lat=43.36&amp;lon=-5.84&amp;radioKm=5&amp;sort=precio&amp;abierta=true</c>.
    /// Las cabeceras <c>Link</c> y <c>X-Total-Count</c> facilitan la navegación entre páginas.
    /// </remarks>
    [HttpGet]
    [AllowAnonymous]
    [ResponseCache(Duration = 60, VaryByQueryKeys = ["*"])]
    [ProducesResponseType<PagedResponse<EstacionResumenDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResponse<EstacionResumenDto>>> Listar([FromQuery] EstacionesQuery query,
        CancellationToken ct)
    {
        Combustible? combustible = null;
        if (!string.IsNullOrWhiteSpace(query.Combustible))
        {
            combustible = await estaciones.BuscarCombustibleAsync(query.Combustible, ct);
            if (combustible is null)
                return ErrorDeValidacion(nameof(query.Combustible), $"El combustible '{query.Combustible}' no existe. Consulta /api/v1/combustibles.");
        }

        var pagina = await estaciones.BuscarAsync(query, combustible, ct);
        Response.AddPaginationHeaders(pagina);
        return Ok(pagina);
    }

    /// <summary>Detalle de una estación con sus precios vigentes.</summary>
    /// <remarks>Devuelve <c>ETag</c>; con <c>If-None-Match</c> responde 304 si no ha cambiado.</remarks>
    [HttpGet("{id:int}", Name = nameof(ObtenerEstacion))]
    [AllowAnonymous]
    [ProducesResponseType<EstacionDetalleDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status304NotModified)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EstacionDetalleDto>> ObtenerEstacion(int id, CancellationToken ct)
    {
        var resultado = await estaciones.ObtenerAsync(id, ct);
        if (resultado is not var (dto, etag))
            return Problem($"No existe la estación {id}.", statusCode: StatusCodes.Status404NotFound, title: "Recurso no encontrado");

        Response.Headers.ETag = etag;
        Response.Headers.CacheControl = "public, max-age=60";
        if (ETags.Coincide(Request.Headers.IfNoneMatch, etag)) return StatusCode(StatusCodes.Status304NotModified);
        return Ok(dto);
    }

    /// <summary>Histórico de precios de una estación (más recientes primero).</summary>
    [HttpGet("{id:int}/precios")]
    [AllowAnonymous]
    [ResponseCache(Duration = 300, VaryByQueryKeys = ["*"])]
    [ProducesResponseType<PagedResponse<PrecioHistoricoDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResponse<PrecioHistoricoDto>>> Historico(int id, [FromQuery] HistoricoPreciosQuery query,
        CancellationToken ct)
    {
        Combustible? combustible = null;
        if (!string.IsNullOrWhiteSpace(query.Combustible))
        {
            combustible = await estaciones.BuscarCombustibleAsync(query.Combustible, ct);
            if (combustible is null)
                return ErrorDeValidacion(nameof(query.Combustible), $"El combustible '{query.Combustible}' no existe.");
        }

        var pagina = await estaciones.HistoricoAsync(id, query, combustible, ct);
        if (pagina is null)
            return Problem($"No existe la estación {id}.", statusCode: StatusCodes.Status404NotFound, title: "Recurso no encontrado");

        Response.AddPaginationHeaders(pagina);
        return Ok(pagina);
    }

    /// <summary>Da de alta una estación manualmente (solo admin).</summary>
    [HttpPost]
    [Authorize(Policy = CarburoPolicies.AdminOnly)]
    [Consumes("application/json")]
    [ProducesResponseType<EstacionDetalleDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EstacionDetalleDto>> Crear(CrearEstacionDto dto, CancellationToken ct)
    {
        var r = await estaciones.CrearAsync(dto, ct);
        if (r.Estado != EstadoResultado.Creado) return ProblemaDe(r);

        var (detalle, etag) = r.Valor;
        Response.Headers.ETag = etag;
        return CreatedAtRoute(nameof(ObtenerEstacion), new { id = detalle.Id }, detalle);
    }

    /// <summary>Modifica parcialmente una estación (solo admin).</summary>
    /// <remarks>Admite <c>If-Match</c> con el ETag para evitar sobrescribir cambios ajenos (412 si no coincide).</remarks>
    [HttpPatch("{id:int}")]
    [Authorize(Policy = CarburoPolicies.AdminOnly)]
    [Consumes("application/json", "application/merge-patch+json")]
    [ProducesResponseType<EstacionDetalleDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed)]
    public async Task<ActionResult<EstacionDetalleDto>> Actualizar(int id, ActualizarEstacionDto dto,
        [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct)
    {
        var r = await estaciones.ActualizarAsync(id, dto, ifMatch, ct);
        if (r.Estado != EstadoResultado.Ok) return ProblemaDe(r);

        var (detalle, etag) = r.Valor;
        Response.Headers.ETag = etag;
        return Ok(detalle);
    }

    /// <summary>Elimina una estación y su histórico (solo admin).</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Policy = CarburoPolicies.AdminOnly)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed)]
    public async Task<IActionResult> Eliminar(int id, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct)
    {
        var r = await estaciones.EliminarAsync(id, ifMatch, ct);
        return r.Estado == EstadoResultado.Ok ? NoContent() : ProblemaDe(r);
    }
}
