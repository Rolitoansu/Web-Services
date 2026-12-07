using Carburo.Data.Api.Domain;
using Carburo.Data.Api.Dtos;
using Carburo.Data.Api.Infrastructure;
using Carburo.Shared.Pagination;
using Microsoft.EntityFrameworkCore;

namespace Carburo.Data.Api.Services;

/// <summary>Estaciones favoritas del usuario autenticado.</summary>
public sealed class FavoritasService(DataDbContext db, TimeProvider tiempo)
{
    public async Task<PagedResponse<EstacionResumenDto>> ListarAsync(Guid userId, PaginationQuery q, CancellationToken ct)
    {
        var estaciones = db.Favoritas.AsNoTracking()
            .Where(f => f.UserId == userId)
            .OrderByDescending(f => f.CreadaEn).ThenBy(f => f.EstacionId)
            .Select(f => f.Estacion);

        var pagina = await EstacionesService.Proyectar(estaciones, null, 0).ToPagedResponseAsync(q.Page, q.PageSize, ct);
        var ahora = HoraPeninsular.Ahora(tiempo);
        return pagina.Map(f => EstacionesService.ADto(f, ahora));
    }

    /// <summary>Idempotente: Creado la primera vez, Ok si ya era favorita.</summary>
    public async Task<Resultado<bool>> AnadirAsync(Guid userId, int estacionId, CancellationToken ct)
    {
        if (!await db.Estaciones.AnyAsync(e => e.Id == estacionId, ct))
            return Resultado<bool>.NoEncontrado($"No existe la estación {estacionId}.");
        if (await db.Favoritas.AnyAsync(f => f.UserId == userId && f.EstacionId == estacionId, ct))
            return Resultado<bool>.Ok(false);

        db.Favoritas.Add(new Favorita { UserId = userId, EstacionId = estacionId, CreadaEn = tiempo.GetUtcNow() });
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Dos peticiones simultáneas: la otra ya la creó. PUT sigue siendo idempotente.
            return Resultado<bool>.Ok(false);
        }

        return Resultado<bool>.Creado(true);
    }

    public async Task<Resultado<bool>> QuitarAsync(Guid userId, int estacionId, CancellationToken ct)
    {
        var borradas = await db.Favoritas.Where(f => f.UserId == userId && f.EstacionId == estacionId).ExecuteDeleteAsync(ct);
        return borradas > 0
            ? Resultado<bool>.Ok(true)
            : Resultado<bool>.NoEncontrado($"La estación {estacionId} no está en tus favoritas.");
    }
}
