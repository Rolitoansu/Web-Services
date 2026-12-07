using System.Globalization;
using Grpc.Core;
using MIW.WS.TrabajoFinal.Api.Data;
using MIW.WS.TrabajoFinal.Api.Model;
using Microsoft.EntityFrameworkCore;

namespace MIW.WS.TrabajoFinal.Api.Grpc
{
    /// <summary>
    /// Recibe del Collector las estaciones y precios y los guarda (insertar o actualizar).
    /// Solo acepta llamadas con la cabecera x-api-key = ApplicationSettings:CollectorApiKey.
    /// </summary>
    public class IngestaGrpcService : Ingesta.IngestaBase
    {
        private readonly DataContext _context;
        private readonly IConfiguration _configuration;

        public IngestaGrpcService(DataContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        public override async Task<UpsertEstacionesReply> UpsertEstaciones(UpsertEstacionesRequest request, ServerCallContext context)
        {
            var apiKey = _configuration.GetValue<string>("ApplicationSettings:CollectorApiKey");
            if (string.IsNullOrEmpty(apiKey) || context.RequestHeaders.GetValue("x-api-key") != apiKey)
                throw new RpcException(new Status(StatusCode.Unauthenticated, "API key no válida."));

            if (!DateOnly.TryParseExact(request.Fecha, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha))
                throw new RpcException(new Status(StatusCode.InvalidArgument, "fecha debe tener formato yyyy-MM-dd."));

            var combustibles = await _context.Combustibles.ToDictionaryAsync(c => c.Codigo);
            var municipios = await _context.Municipios.ToDictionaryAsync(m => m.MunicipioId);
            var extCodes = request.Estaciones.Select(e => e.ExtCode).ToList();
            var estaciones = await _context.Estaciones.Where(e => extCodes.Contains(e.ExtCode)).ToDictionaryAsync(e => e.ExtCode);
            var ids = estaciones.Values.Select(e => e.EstacionDeServicioId).ToList();
            var preciosDelDia = await _context.Precios.Where(p => p.Fecha == fecha && ids.Contains(p.EstacionDeServicioId))
                .ToDictionaryAsync(p => (p.EstacionDeServicioId, p.CombustibleId));

            int creadas = 0, preciosGuardados = 0;
            foreach (var msg in request.Estaciones.DistinctBy(e => e.ExtCode))
            {
                if (!municipios.TryGetValue(msg.MunicipioId, out var municipio))
                {
                    municipio = new Municipio { MunicipioId = msg.MunicipioId, Nombre = msg.MunicipioNombre };
                    _context.Municipios.Add(municipio);
                    municipios[msg.MunicipioId] = municipio;
                }

                if (!estaciones.TryGetValue(msg.ExtCode, out var estacion))
                {
                    estacion = new EstacionDeServicio { ExtCode = msg.ExtCode };
                    _context.Estaciones.Add(estacion);
                    estaciones[msg.ExtCode] = estacion;
                    creadas++;
                }

                estacion.Rotulo = msg.Rotulo;
                estacion.Horario = msg.Horario;
                estacion.Direccion = msg.Direccion;
                estacion.Localidad = msg.Localidad;
                estacion.CodigoPostal = msg.CodigoPostal;
                estacion.Latitud = msg.Latitud;
                estacion.Longitud = msg.Longitud;
                estacion.Margen = msg.Margen;
                estacion.Remision = msg.Remision;
                estacion.TipoVenta = msg.TipoVenta;
                estacion.Municipio = municipio;
                estacion.UltimaActualizacion = DateTime.Now;

                foreach (var p in msg.Precios)
                {
                    if (!combustibles.TryGetValue(p.CombustibleCodigo, out var combustible)) continue;
                    var precio = Math.Round((decimal)p.Precio, 3);

                    if (estacion.EstacionDeServicioId != 0 &&
                        preciosDelDia.TryGetValue((estacion.EstacionDeServicioId, combustible.CombustibleId), out var existente))
                    {
                        existente.Precio = precio;
                    }
                    else
                    {
                        estacion.Precios.Add(new PrecioCombustible { Combustible = combustible, Fecha = fecha, Precio = precio });
                    }
                    preciosGuardados++;
                }
            }

            await _context.SaveChangesAsync();

            return new UpsertEstacionesReply
            {
                EstacionesRecibidas = request.Estaciones.Count,
                EstacionesCreadas = creadas,
                PreciosGuardados = preciosGuardados
            };
        }
    }
}
