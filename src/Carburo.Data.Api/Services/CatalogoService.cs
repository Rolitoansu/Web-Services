using Carburo.Data.Api.Dtos;
using Carburo.Data.Api.Infrastructure;
using Carburo.Shared.Pagination;
using Microsoft.EntityFrameworkCore;

namespace Carburo.Data.Api.Services;

/// <summary>Consultas de catálogos: municipios y combustibles.</summary>
public sealed class CatalogoService(DataDbContext db)
{
    public Task<PagedResponse<MunicipioDto>> MunicipiosAsync(MunicipiosQuery q, CancellationToken ct)
    {
        var query = db.Municipios.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q.Q)) query = query.Where(m => m.Nombre.Contains(q.Q.Trim()));

        return query.OrderBy(m => m.Nombre).ThenBy(m => m.Id)
            .Select(m => new MunicipioDto(m.Id, m.Nombre, m.Estaciones.Count))
            .ToPagedResponseAsync(q.Page, q.PageSize, ct);
    }

    public Task<MunicipioDto?> MunicipioAsync(int id, CancellationToken ct) =>
        db.Municipios.AsNoTracking().Where(m => m.Id == id)
            .Select(m => new MunicipioDto(m.Id, m.Nombre, m.Estaciones.Count))
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<CombustibleDto>> CombustiblesAsync(CancellationToken ct) =>
        await db.Combustibles.AsNoTracking().OrderBy(c => c.Id)
            .Select(c => new CombustibleDto(c.Codigo, c.Nombre, c.Unidad))
            .ToListAsync(ct);

    public Task<CombustibleDto?> CombustibleAsync(string codigo, CancellationToken ct) =>
        db.Combustibles.AsNoTracking().Where(c => c.Codigo == codigo.ToUpper())
            .Select(c => new CombustibleDto(c.Codigo, c.Nombre, c.Unidad))
            .FirstOrDefaultAsync(ct);

    public async Task<EstadisticasCombustibleDto?> EstadisticasAsync(string codigo, int? municipioId, CancellationToken ct)
    {
        var c = await db.Combustibles.AsNoTracking().FirstOrDefaultAsync(x => x.Codigo == codigo.ToUpper(), ct);
        if (c is null) return null;

        var precios = db.CombustiblesDisponibles.AsNoTracking().Where(d => d.CombustibleId == c.Id);
        if (municipioId is int mid) precios = precios.Where(d => d.Estacion.MunicipioId == mid);

        var stats = await precios
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Numero = g.Count(),
                Min = g.Min(d => d.PrecioActual),
                Max = g.Max(d => d.PrecioActual),
                Media = g.Average(d => d.PrecioActual),
                Fecha = g.Max(d => d.Fecha)
            })
            .FirstOrDefaultAsync(ct);

        return new EstadisticasCombustibleDto(c.Codigo, c.Nombre, c.Unidad, stats?.Numero ?? 0,
            stats?.Min, stats?.Max, stats is null ? null : Math.Round(stats.Media, 3), stats?.Fecha);
    }
}
