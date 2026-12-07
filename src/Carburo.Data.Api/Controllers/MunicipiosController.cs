using Carburo.Data.Api.Dtos;
using Carburo.Data.Api.Services;
using Carburo.Shared.Pagination;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Carburo.Data.Api.Controllers;

/// <summary>Municipios de Asturias con estaciones.</summary>
[Route("api/v1/municipios")]
[AllowAnonymous]
public sealed class MunicipiosController(CatalogoService catalogo) : ApiControllerBase
{
    /// <summary>Lista municipios (filtrables por nombre) con su número de estaciones.</summary>
    [HttpGet]
    [ResponseCache(Duration = 3600, VaryByQueryKeys = ["*"])]
    [ProducesResponseType<PagedResponse<MunicipioDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResponse<MunicipioDto>>> Listar([FromQuery] MunicipiosQuery query, CancellationToken ct)
    {
        var pagina = await catalogo.MunicipiosAsync(query, ct);
        Response.AddPaginationHeaders(pagina);
        return Ok(pagina);
    }

    /// <summary>Un municipio. Sus estaciones: <c>GET /api/v1/estaciones?municipioId={id}</c>.</summary>
    [HttpGet("{id:int}")]
    [ResponseCache(Duration = 3600)]
    [ProducesResponseType<MunicipioDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MunicipioDto>> Obtener(int id, CancellationToken ct) =>
        await catalogo.MunicipioAsync(id, ct) is { } m
            ? Ok(m)
            : Problem($"No existe el municipio {id}.", statusCode: StatusCodes.Status404NotFound, title: "Recurso no encontrado");
}
