using Carburo.Data.Api.Dtos;
using Carburo.Data.Api.Services;
using Carburo.Shared.Pagination;
using Carburo.Shared.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Carburo.Data.Api.Controllers;

/// <summary>Estaciones favoritas del usuario autenticado ("me" = el usuario del token).</summary>
[Route("api/v1/usuarios/me/favoritas")]
[Authorize(Policy = CarburoPolicies.Authenticated)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public sealed class FavoritasController(FavoritasService favoritas) : ApiControllerBase
{
    private Guid UserId => Guid.Parse(User.FindFirst(CarburoClaims.Subject)!.Value);

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType<PagedResponse<EstacionResumenDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<EstacionResumenDto>>> Listar([FromQuery] PaginationQuery query, CancellationToken ct)
    {
        var pagina = await favoritas.ListarAsync(UserId, query, ct);
        Response.AddPaginationHeaders(pagina);
        return Ok(pagina);
    }

    /// <summary>Marca una estación como favorita. Idempotente: 201 la primera vez, 204 si ya lo era.</summary>
    [HttpPut("{estacionId:int}")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Anadir(int estacionId, CancellationToken ct)
    {
        var r = await favoritas.AnadirAsync(UserId, estacionId, ct);
        return r.Estado switch
        {
            EstadoResultado.Creado => Created($"/api/v1/usuarios/me/favoritas/{estacionId}", null),
            EstadoResultado.Ok => NoContent(),
            _ => ProblemaDe(r)
        };
    }

    [HttpDelete("{estacionId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Quitar(int estacionId, CancellationToken ct)
    {
        var r = await favoritas.QuitarAsync(UserId, estacionId, ct);
        return r.Estado == EstadoResultado.Ok ? NoContent() : ProblemaDe(r);
    }
}
