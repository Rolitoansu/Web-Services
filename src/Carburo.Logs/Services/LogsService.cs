using System.Text.Json;
using Carburo.Logs.Domain;
using Carburo.Logs.Dtos;
using Carburo.Logs.Infrastructure;
using Carburo.Shared.Contracts;
using Carburo.Shared.Pagination;
using Microsoft.EntityFrameworkCore;

namespace Carburo.Logs.Services;

public sealed class LogsService(LogsDbContext db, TimeProvider tiempo)
{
    /// <summary>Guarda un lote. El servicio emisor se fuerza al autenticado para que nadie firme por otro.</summary>
    public async Task<int> GuardarAsync(IEnumerable<LogEntryDto> lote, string? servicioAutenticado, CancellationToken ct)
    {
        var ahora = tiempo.GetUtcNow();
        var entradas = lote.Select(dto => AEntidad(dto, servicioAutenticado ?? dto.Service, ahora)).ToList();
        db.Logs.AddRange(entradas);
        await db.SaveChangesAsync(ct);
        return entradas.Count;
    }

    public Task<PagedResponse<LogEntryResponse>> BuscarAsync(LogsQuery q, CancellationToken ct)
    {
        var query = db.Logs.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q.Service)) query = query.Where(l => l.Service == q.Service);
        if (q.MinLevel is { } nivel) query = query.Where(l => l.LevelValue >= (int)nivel);
        if (q.Desde is { } desde) query = query.Where(l => l.Timestamp >= desde);
        if (q.Hasta is { } hasta) query = query.Where(l => l.Timestamp <= hasta);
        if (!string.IsNullOrWhiteSpace(q.CorrelationId)) query = query.Where(l => l.CorrelationId == q.CorrelationId);
        if (!string.IsNullOrWhiteSpace(q.Q)) query = query.Where(l => l.Message.Contains(q.Q));

        query = q.Sort == "timestamp"
            ? query.OrderBy(l => l.Timestamp).ThenBy(l => l.Id)
            : query.OrderByDescending(l => l.Timestamp).ThenByDescending(l => l.Id);

        return Paginar(query, q.Page, q.PageSize, ct);
    }

    public async Task<LogEntryResponse?> ObtenerAsync(long id, CancellationToken ct)
    {
        var l = await db.Logs.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        return l is null ? null : ARespuesta(l);
    }

    public async Task<IReadOnlyList<ResumenLogsDto>> ResumenAsync(ResumenQuery q, CancellationToken ct)
    {
        var desde = q.Desde ?? tiempo.GetUtcNow().AddHours(-24);
        var query = db.Logs.AsNoTracking().Where(l => l.Timestamp >= desde);
        if (q.Hasta is { } hasta) query = query.Where(l => l.Timestamp <= hasta);

        return await query
            .GroupBy(l => new { l.Service, l.Level, l.LevelValue })
            .OrderBy(g => g.Key.Service).ThenByDescending(g => g.Key.LevelValue)
            .Select(g => new ResumenLogsDto(g.Key.Service, g.Key.Level, g.Count()))
            .ToListAsync(ct);
    }

    public Task<int> PurgarAsync(DateTimeOffset anteriorA, CancellationToken ct) =>
        db.Logs.Where(l => l.Timestamp < anteriorA).ExecuteDeleteAsync(ct);

    internal static LogEntry AEntidad(LogEntryDto dto, string servicio, DateTimeOffset recibido)
    {
        var nivel = Enum.TryParse<LogLevel>(dto.Level, ignoreCase: true, out var n) ? n : LogLevel.Information;
        return new LogEntry
        {
            Timestamp = dto.Timestamp,
            RecibidoEn = recibido,
            Service = servicio,
            Level = nivel.ToString(),
            LevelValue = (int)nivel,
            Category = dto.Category,
            Message = dto.Message,
            Exception = dto.Exception,
            CorrelationId = dto.CorrelationId,
            EventId = dto.EventId,
            PropertiesJson = dto.Properties is { Count: > 0 } p ? JsonSerializer.Serialize(p) : null
        };
    }

    private static async Task<PagedResponse<LogEntryResponse>> Paginar(IQueryable<LogEntry> query, int page, int pageSize,
        CancellationToken ct)
    {
        var pagina = await query.ToPagedResponseAsync(page, pageSize, ct);
        return pagina.Map(ARespuesta);
    }

    private static LogEntryResponse ARespuesta(LogEntry l) => new(
        l.Id, l.Timestamp, l.Service, l.Level, l.Category, l.Message, l.Exception, l.CorrelationId, l.EventId,
        l.PropertiesJson is null ? null : JsonSerializer.Deserialize<Dictionary<string, string?>>(l.PropertiesJson));
}
