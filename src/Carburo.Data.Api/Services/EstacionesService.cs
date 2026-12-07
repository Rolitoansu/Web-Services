using Carburo.Data.Api.Domain;
using Carburo.Data.Api.Dtos;
using Carburo.Data.Api.Infrastructure;
using Carburo.Shared.Pagination;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;

namespace Carburo.Data.Api.Services;

public sealed class EstacionesService(DataDbContext db, TimeProvider tiempo, ILogger<EstacionesService> logger)
{
    /// <summary>Fila intermedia que se materializa desde SQL; luego se calcula "abierta ahora".</summary>
    internal sealed record FilaEstacion(
        int Id, int ExtCode, string Rotulo, string Direccion, string Localidad, string CodigoPostal,
        int MunicipioId, string MunicipioNombre, Point Ubicacion, string Horario, double? DistanciaM, decimal? Precio);

    public Task<Combustible?> BuscarCombustibleAsync(string codigo, CancellationToken ct) =>
        db.Combustibles.AsNoTracking().FirstOrDefaultAsync(c => c.Codigo == codigo.ToUpper(), ct);

    /// <summary>Listado con filtros, ordenación y paginación.</summary>
    public async Task<PagedResponse<EstacionResumenDto>> BuscarAsync(EstacionesQuery q, Combustible? combustible,
        CancellationToken ct)
    {
        var query = db.Estaciones.AsNoTracking();
        var combId = combustible?.Id ?? 0;
        var punto = q.TienePosicion ? EstacionDeServicio.CrearUbicacion(q.Lat!.Value, q.Lon!.Value) : null;

        // ---- Filtros ----
        if (!string.IsNullOrWhiteSpace(q.Q))
        {
            var texto = q.Q.Trim();
            query = query.Where(e => e.Rotulo.Contains(texto) || e.Direccion.Contains(texto) || e.Localidad.Contains(texto));
        }
        if (q.MunicipioId is int municipioId) query = query.Where(e => e.MunicipioId == municipioId);
        if (q.CodigoPostal is { } cp) query = query.Where(e => e.CodigoPostal == cp);
        if (q.SoloVentaPublica == true) query = query.Where(e => e.TipoVenta == TipoVenta.Publica);
        if (combustible is not null)
        {
            var min = q.PrecioMin ?? 0m;
            var max = q.PrecioMax ?? decimal.MaxValue;
            query = query.Where(e => e.CombustiblesDisponibles.Any(d =>
                d.CombustibleId == combId && d.PrecioActual >= min && d.PrecioActual <= max));
        }
        if (punto is not null && q.RadioKm is double radioKm)
        {
            var metros = radioKm * 1000;
            query = query.Where(e => e.Ubicacion.Distance(punto) <= metros);
        }

        // ---- Ordenación (siempre con desempate por Id para que la paginación sea estable) ----
        var (campo, desc) = q.Orden;
        IOrderedQueryable<EstacionDeServicio> ordenada = campo switch
        {
            "precio" => Ordenar(query, e => e.CombustiblesDisponibles
                .Where(d => d.CombustibleId == combId).Select(d => d.PrecioActual).FirstOrDefault(), desc),
            "distancia" => Ordenar(query, e => e.Ubicacion.Distance(punto), desc),
            "municipio" => Ordenar(query, e => e.Municipio.Nombre, desc),
            _ => Ordenar(query, e => e.Rotulo, desc)
        };
        ordenada = ordenada.ThenBy(e => e.Id);

        // ---- Proyección ----
        var filas = Proyectar(ordenada, punto, combId);
        var ahora = HoraPeninsular.Ahora(tiempo);

        if (q.Abierta is null)
        {
            var pagina = await filas.ToPagedResponseAsync(q.Page, q.PageSize, ct);
            return pagina.Map(f => ADto(f, ahora));
        }

        // "Abierta ahora" depende de interpretar el texto del horario, que no es traducible a SQL:
        // se filtra en memoria (Asturias tiene pocos cientos de estaciones) y luego se pagina.
        var todas = await filas.ToListAsync(ct);
        return todas.Select(f => ADto(f, ahora))
            .Where(d => d.AbiertaAhora == q.Abierta)
            .ToList()
            .ToPagedResponse(q.Page, q.PageSize);
    }

    public async Task<(EstacionDetalleDto Dto, string ETag)?> ObtenerAsync(int id, CancellationToken ct)
    {
        var e = await db.Estaciones.AsNoTracking()
            .Include(x => x.Municipio)
            .Include(x => x.CombustiblesDisponibles).ThenInclude(d => d.Combustible)
            .AsSplitQuery()
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        return e is null ? null : (ADetalle(e), ETags.Desde(e.RowVersion));
    }

    public async Task<PagedResponse<PrecioHistoricoDto>?> HistoricoAsync(int id, HistoricoPreciosQuery q,
        Combustible? combustible, CancellationToken ct)
    {
        if (!await db.Estaciones.AnyAsync(e => e.Id == id, ct)) return null;

        var query = db.Precios.AsNoTracking().Where(p => p.EstacionId == id);
        if (combustible is not null) query = query.Where(p => p.CombustibleId == combustible.Id);
        if (q.Desde is DateOnly desde) query = query.Where(p => p.Fecha >= desde);
        if (q.Hasta is DateOnly hasta) query = query.Where(p => p.Fecha <= hasta);

        return await query
            .OrderByDescending(p => p.Fecha).ThenBy(p => p.Combustible.Codigo)
            .Select(p => new PrecioHistoricoDto(p.Fecha, p.Combustible.Codigo, p.Precio))
            .ToPagedResponseAsync(q.Page, q.PageSize, ct);
    }

    // ================= Escritura (solo admin) =================

    public async Task<Resultado<(EstacionDetalleDto Dto, string ETag)>> CrearAsync(CrearEstacionDto dto, CancellationToken ct)
    {
        if (await db.Estaciones.AnyAsync(e => e.ExtCode == dto.ExtCode, ct))
            return Resultado<(EstacionDetalleDto, string)>.Conflicto($"Ya existe una estación con extCode {dto.ExtCode}.");
        if (!await db.Municipios.AnyAsync(m => m.Id == dto.MunicipioId, ct))
            return Resultado<(EstacionDetalleDto, string)>.Invalido($"El municipio {dto.MunicipioId} no existe.");

        var estacion = new EstacionDeServicio
        {
            ExtCode = dto.ExtCode,
            Rotulo = dto.Rotulo.Trim(),
            Horario = dto.Horario.Trim(),
            Direccion = dto.Direccion.Trim(),
            Localidad = dto.Localidad.Trim(),
            CodigoPostal = dto.CodigoPostal,
            MunicipioId = dto.MunicipioId,
            Ubicacion = EstacionDeServicio.CrearUbicacion(dto.Latitud, dto.Longitud),
            Margen = dto.Margen,
            Remision = dto.Remision,
            TipoVenta = dto.TipoVenta,
            UltimaActualizacion = tiempo.GetUtcNow()
        };
        db.Estaciones.Add(estacion);
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Estación {EstacionId} (extCode {ExtCode}) creada manualmente", estacion.Id, estacion.ExtCode);

        var creada = await ObtenerAsync(estacion.Id, ct);
        return Resultado<(EstacionDetalleDto, string)>.Creado(creada!.Value);
    }

    public async Task<Resultado<(EstacionDetalleDto Dto, string ETag)>> ActualizarAsync(int id, ActualizarEstacionDto dto,
        string? ifMatch, CancellationToken ct)
    {
        var e = await db.Estaciones.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e is null) return Resultado<(EstacionDetalleDto, string)>.NoEncontrado($"No existe la estación {id}.");

        if (ifMatch is not null && !ETags.Coincide(ifMatch, ETags.Desde(e.RowVersion)))
            return Resultado<(EstacionDetalleDto, string)>.PrecondicionFallida(
                "La estación ha cambiado desde que la leíste (If-Match no coincide).");

        if (dto.MunicipioId is int municipioId && !await db.Municipios.AnyAsync(m => m.Id == municipioId, ct))
            return Resultado<(EstacionDetalleDto, string)>.Invalido($"El municipio {municipioId} no existe.");

        if (dto.Rotulo is not null) e.Rotulo = dto.Rotulo.Trim();
        if (dto.Horario is not null) e.Horario = dto.Horario.Trim();
        if (dto.Direccion is not null) e.Direccion = dto.Direccion.Trim();
        if (dto.Localidad is not null) e.Localidad = dto.Localidad.Trim();
        if (dto.CodigoPostal is not null) e.CodigoPostal = dto.CodigoPostal;
        if (dto.MunicipioId is int mid) e.MunicipioId = mid;
        if (dto.Latitud is not null || dto.Longitud is not null)
            e.Ubicacion = EstacionDeServicio.CrearUbicacion(dto.Latitud ?? e.Latitud, dto.Longitud ?? e.Longitud);
        if (dto.Margen is { } margen) e.Margen = margen;
        if (dto.Remision is { } remision) e.Remision = remision;
        if (dto.TipoVenta is { } tipoVenta) e.TipoVenta = tipoVenta;
        e.UltimaActualizacion = tiempo.GetUtcNow();

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Resultado<(EstacionDetalleDto, string)>.PrecondicionFallida("La estación fue modificada a la vez por otra petición.");
        }

        logger.LogInformation("Estación {EstacionId} modificada", id);
        return Resultado<(EstacionDetalleDto, string)>.Ok((await ObtenerAsync(id, ct))!.Value);
    }

    public async Task<Resultado<bool>> EliminarAsync(int id, string? ifMatch, CancellationToken ct)
    {
        var e = await db.Estaciones.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e is null) return Resultado<bool>.NoEncontrado($"No existe la estación {id}.");
        if (ifMatch is not null && !ETags.Coincide(ifMatch, ETags.Desde(e.RowVersion)))
            return Resultado<bool>.PrecondicionFallida("La estación ha cambiado desde que la leíste (If-Match no coincide).");

        db.Estaciones.Remove(e);
        await db.SaveChangesAsync(ct);
        logger.LogWarning("Estación {EstacionId} (extCode {ExtCode}) eliminada", id, e.ExtCode);
        return Resultado<bool>.Ok(true);
    }

    // ================= Helpers =================

    internal static IQueryable<FilaEstacion> Proyectar(IQueryable<EstacionDeServicio> query, Point? punto, int combId) =>
        punto is null
            ? query.Select(e => new FilaEstacion(e.Id, e.ExtCode, e.Rotulo, e.Direccion, e.Localidad, e.CodigoPostal,
                e.MunicipioId, e.Municipio.Nombre, e.Ubicacion, e.Horario, null,
                e.CombustiblesDisponibles.Where(d => d.CombustibleId == combId).Select(d => (decimal?)d.PrecioActual).FirstOrDefault()))
            : query.Select(e => new FilaEstacion(e.Id, e.ExtCode, e.Rotulo, e.Direccion, e.Localidad, e.CodigoPostal,
                e.MunicipioId, e.Municipio.Nombre, e.Ubicacion, e.Horario, e.Ubicacion.Distance(punto),
                e.CombustiblesDisponibles.Where(d => d.CombustibleId == combId).Select(d => (decimal?)d.PrecioActual).FirstOrDefault()));

    internal static EstacionResumenDto ADto(FilaEstacion f, DateTime ahora) => new(
        f.Id, f.ExtCode, f.Rotulo, f.Direccion, f.Localidad, f.CodigoPostal,
        new MunicipioRefDto(f.MunicipioId, f.MunicipioNombre),
        f.Ubicacion.Y, f.Ubicacion.X, f.Horario,
        HorarioParser.EstaAbierta(f.Horario, ahora),
        f.DistanciaM is double m ? Math.Round(m / 1000, 2) : null,
        f.Precio);

    private EstacionDetalleDto ADetalle(EstacionDeServicio e) => new(
        e.Id, e.ExtCode, e.Rotulo, e.Direccion, e.Localidad, e.CodigoPostal,
        new MunicipioRefDto(e.MunicipioId, e.Municipio.Nombre),
        e.Latitud, e.Longitud, e.Horario,
        HorarioParser.EstaAbierta(e.Horario, HoraPeninsular.Ahora(tiempo)),
        e.Margen, e.Remision, e.TipoVenta, e.PorcentajeBioetanol, e.PorcentajeEsterMetilico, e.UltimaActualizacion,
        e.CombustiblesDisponibles
            .OrderBy(d => d.CombustibleId)
            .Select(d => new PrecioActualDto(d.Combustible.Codigo, d.Combustible.Nombre, d.Combustible.Unidad, d.PrecioActual, d.Fecha))
            .ToList());

    private static IOrderedQueryable<EstacionDeServicio> Ordenar<TKey>(IQueryable<EstacionDeServicio> q,
        System.Linq.Expressions.Expression<Func<EstacionDeServicio, TKey>> clave, bool desc) =>
        desc ? q.OrderByDescending(clave) : q.OrderBy(clave);
}
