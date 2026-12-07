using Carburo.Contracts.Ingesta.V1;
using Carburo.Data.Api.Domain;
using Carburo.Data.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Carburo.Data.Api.Services;

public sealed record ResumenIngesta(int Recibidas, int Creadas, int Actualizadas, int PreciosGuardados,
    IReadOnlyCollection<string> CombustiblesDesconocidos);

/// <summary>
/// Inserta o actualiza las estaciones y precios recibidos del Collector. Es idempotente:
/// procesar dos veces el mismo lote deja la BD igual. Todo se guarda en un único
/// SaveChanges, es decir, en una sola transacción.
/// <para>
/// Si el lote es de una fecha anterior a la última guardada (relleno de históricos) solo
/// se añaden precios al histórico: no se tocan los datos ni los precios vigentes de las
/// estaciones, para no "volver al pasado".
/// </para>
/// </summary>
public sealed class IngestaService(DataDbContext db, TimeProvider tiempo, ILogger<IngestaService> logger)
{
    public async Task<ResumenIngesta> UpsertAsync(DateOnly fecha, IReadOnlyList<Estacion> lote, CancellationToken ct)
    {
        var ahora = tiempo.GetUtcNow();
        var ultimaFecha = await db.Precios.MaxAsync(p => (DateOnly?)p.Fecha, ct);
        var esActual = ultimaFecha is null || fecha >= ultimaFecha;

        var combustibles = await db.Combustibles.ToDictionaryAsync(c => c.Codigo, ct);
        var desconocidos = new HashSet<string>();

        // ---- Municipios ----
        var municipiosLote = lote.GroupBy(e => e.MunicipioId).ToDictionary(g => g.Key, g => g.First().MunicipioNombre);
        var idsMunicipio = municipiosLote.Keys.ToList();
        var municipios = await db.Municipios.Where(m => idsMunicipio.Contains(m.Id)).ToDictionaryAsync(m => m.Id, ct);
        foreach (var (id, nombre) in municipiosLote)
        {
            if (!municipios.TryGetValue(id, out var m))
            {
                m = new Municipio { Id = id, Nombre = nombre.Trim() };
                db.Municipios.Add(m);
                municipios[id] = m;
            }
            else if (esActual && m.Nombre != nombre.Trim())
            {
                m.Nombre = nombre.Trim();
            }
        }

        // ---- Estaciones existentes y precios ya guardados para esa fecha ----
        var extCodes = lote.Select(e => e.ExtCode).Distinct().ToList();
        var estaciones = await db.Estaciones
            .Include(e => e.CombustiblesDisponibles)
            .Where(e => extCodes.Contains(e.ExtCode))
            .ToDictionaryAsync(e => e.ExtCode, ct);
        var idsEstacion = estaciones.Values.Select(e => e.Id).ToList();
        var preciosDelDia = await db.Precios
            .Where(p => p.Fecha == fecha && idsEstacion.Contains(p.EstacionId))
            .ToDictionaryAsync(p => (p.EstacionId, p.CombustibleId), ct);

        int creadas = 0, actualizadas = 0, preciosGuardados = 0;

        foreach (var msg in lote.DistinctBy(e => e.ExtCode))
        {
            var nueva = !estaciones.TryGetValue(msg.ExtCode, out var estacion);
            if (nueva)
            {
                estacion = new EstacionDeServicio
                {
                    ExtCode = msg.ExtCode,
                    Rotulo = "", Horario = "", Direccion = "", Localidad = "", CodigoPostal = "",
                    Ubicacion = EstacionDeServicio.CrearUbicacion(msg.Latitud, msg.Longitud)
                };
                AplicarDatos(estacion, msg);
                estacion.MunicipioId = msg.MunicipioId;
                estacion.UltimaActualizacion = ahora;
                db.Estaciones.Add(estacion);
                estaciones[msg.ExtCode] = estacion;
                creadas++;
            }

            var cambiada = !nueva && esActual && AplicarDatos(estacion!, msg);

            foreach (var precioMsg in msg.Precios)
            {
                if (!combustibles.TryGetValue(precioMsg.CombustibleCodigo, out var combustible))
                {
                    desconocidos.Add(precioMsg.CombustibleCodigo);
                    continue;
                }

                var precio = Math.Round((decimal)precioMsg.Precio, 3);
                if (precio <= 0) continue;

                // Histórico
                if (!nueva && preciosDelDia.TryGetValue((estacion!.Id, combustible.Id), out var existente))
                {
                    if (existente.Precio != precio) { existente.Precio = precio; preciosGuardados++; }
                }
                else
                {
                    estacion!.Precios.Add(new PrecioCombustible { Combustible = combustible, Fecha = fecha, Precio = precio });
                    preciosGuardados++;
                }

                // Precio vigente
                if (!esActual && !nueva) continue;
                var disponible = estacion!.CombustiblesDisponibles.FirstOrDefault(d => d.CombustibleId == combustible.Id);
                if (disponible is null)
                {
                    estacion.CombustiblesDisponibles.Add(new CombustibleDisponible
                        { CombustibleId = combustible.Id, PrecioActual = precio, Fecha = fecha });
                    cambiada = true;
                }
                else if (disponible.PrecioActual != precio || disponible.Fecha != fecha)
                {
                    disponible.PrecioActual = precio;
                    disponible.Fecha = fecha;
                    cambiada = true;
                }
            }

            // Combustibles que la estación ha dejado de vender
            if (esActual && !nueva)
            {
                var codigos = msg.Precios.Where(p => p.Precio > 0).Select(p => p.CombustibleCodigo).ToHashSet();
                var retirados = estacion!.CombustiblesDisponibles
                    .Where(d => !codigos.Contains(combustibles.Values.First(c => c.Id == d.CombustibleId).Codigo))
                    .ToList();
                foreach (var r in retirados) { estacion.CombustiblesDisponibles.Remove(r); cambiada = true; }
            }

            if (cambiada && !nueva)
            {
                estacion!.UltimaActualizacion = ahora;
                actualizadas++;
            }
        }

        await db.SaveChangesAsync(ct);

        logger.LogInformation(
            "Ingesta {Fecha} ({Tipo}): {Recibidas} estaciones, {Creadas} creadas, {Actualizadas} actualizadas, {Precios} precios guardados",
            fecha, esActual ? "actual" : "histórica", lote.Count, creadas, actualizadas, preciosGuardados);
        if (desconocidos.Count > 0)
            logger.LogWarning("Combustibles desconocidos ignorados: {Codigos}", string.Join(", ", desconocidos));

        return new ResumenIngesta(lote.Count, creadas, actualizadas, preciosGuardados, desconocidos);
    }

    public async Task<(DateOnly? UltimaFecha, int TotalEstaciones)> EstadoAsync(CancellationToken ct) =>
        (await db.Precios.MaxAsync(p => (DateOnly?)p.Fecha, ct), await db.Estaciones.CountAsync(ct));

    /// <summary>Copia los datos descriptivos del mensaje. Devuelve true si algo cambió.</summary>
    private static bool AplicarDatos(EstacionDeServicio e, Estacion msg)
    {
        var cambios = false;
        void Set<T>(T actual, T nuevo, Action<T> asignar)
        {
            if (EqualityComparer<T>.Default.Equals(actual, nuevo)) return;
            asignar(nuevo);
            cambios = true;
        }

        Set(e.Rotulo, Recortar(msg.Rotulo, 100), v => e.Rotulo = v);
        Set(e.Horario, Recortar(msg.Horario, 250), v => e.Horario = v);
        Set(e.Direccion, Recortar(msg.Direccion, 250), v => e.Direccion = v);
        Set(e.Localidad, Recortar(msg.Localidad, 100), v => e.Localidad = v);
        Set(e.CodigoPostal, msg.CodigoPostal.Trim().PadLeft(5, '0'), v => e.CodigoPostal = v);
        Set(e.MunicipioId, msg.MunicipioId, v => e.MunicipioId = v);
        Set(e.Margen, ParseMargen(msg.Margen), v => e.Margen = v);
        Set(e.Remision, ParseRemision(msg.Remision), v => e.Remision = v);
        Set(e.TipoVenta, ParseVenta(msg.TipoVenta), v => e.TipoVenta = v);
        Set(e.PorcentajeBioetanol, Math.Round((decimal)msg.PorcentajeBioetanol, 2), v => e.PorcentajeBioetanol = v);
        Set(e.PorcentajeEsterMetilico, Math.Round((decimal)msg.PorcentajeEsterMetilico, 2), v => e.PorcentajeEsterMetilico = v);

        if (Math.Abs(e.Ubicacion.Y - msg.Latitud) > 1e-7 || Math.Abs(e.Ubicacion.X - msg.Longitud) > 1e-7)
        {
            e.Ubicacion = EstacionDeServicio.CrearUbicacion(msg.Latitud, msg.Longitud);
            cambios = true;
        }

        return cambios;
    }

    private static string Recortar(string valor, int max)
    {
        var v = valor.Trim();
        return v.Length <= max ? v : v[..max];
    }

    internal static Margen ParseMargen(string v) => v.Trim().ToUpperInvariant() switch
    {
        "D" => Margen.Derecho,
        "I" => Margen.Izquierdo,
        _ => Margen.NoAplica
    };

    internal static Remision ParseRemision(string v) =>
        v.Trim().Equals("om", StringComparison.OrdinalIgnoreCase) ? Remision.Om : Remision.Dm;

    internal static TipoVenta ParseVenta(string v) =>
        v.Trim().Equals("R", StringComparison.OrdinalIgnoreCase) ? TipoVenta.Restringida : TipoVenta.Publica;
}
