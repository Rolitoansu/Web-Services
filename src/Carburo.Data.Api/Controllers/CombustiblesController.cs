using Carburo.Data.Api.Dtos;
using Carburo.Data.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Carburo.Data.Api.Controllers;

/// <summary>Catálogo de combustibles y estadísticas de precio.</summary>
[Route("api/v1/combustibles")]
[AllowAnonymous]
public sealed class CombustiblesController(CatalogoService catalogo) : ApiControllerBase
{
    /// <summary>Todos los combustibles (catálogo pequeño y fijo: sin paginar).</summary>
    [HttpGet]
    [ResponseCache(Duration = 86400)]
    [ProducesResponseType<IReadOnlyList<CombustibleDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CombustibleDto>>> Listar(CancellationToken ct) =>
        Ok(await catalogo.CombustiblesAsync(ct));

    [HttpGet("{codigo}")]
    [ResponseCache(Duration = 86400)]
    [ProducesResponseType<CombustibleDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CombustibleDto>> Obtener(string codigo, CancellationToken ct) =>
        await catalogo.CombustibleAsync(codigo, ct) is { } c
            ? Ok(c)
            : Problem($"No existe el combustible '{codigo}'.", statusCode: StatusCodes.Status404NotFound, title: "Recurso no encontrado");

    /// <summary>Precio mínimo, máximo y medio vigente (en Asturias o en un municipio).</summary>
    [HttpGet("{codigo}/estadisticas")]
    [ResponseCache(Duration = 300, VaryByQueryKeys = ["*"])]
    [ProducesResponseType<EstadisticasCombustibleDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EstadisticasCombustibleDto>> Estadisticas(string codigo, [FromQuery] int? municipioId,
        CancellationToken ct) =>
        await catalogo.EstadisticasAsync(codigo, municipioId, ct) is { } e
            ? Ok(e)
            : Problem($"No existe el combustible '{codigo}'.", statusCode: StatusCodes.Status404NotFound, title: "Recurso no encontrado");
}
