using System.Globalization;
using Carburo.Contracts.Ingesta.V1;
using Carburo.Data.Api.Services;
using Carburo.Shared.Security;
using Grpc.Core;
using Microsoft.AspNetCore.Authorization;

namespace Carburo.Data.Api.Grpc;

/// <summary>
/// Endpoint gRPC (HTTP/2, puerto interno) por el que Carburo.Collector entrega los datos.
/// Solo accesible para servicios autenticados con API key.
/// </summary>
[Authorize(Policy = CarburoPolicies.ServiceOnly)]
public sealed class IngestaEstacionesGrpcService(IngestaService ingesta) : IngestaEstaciones.IngestaEstacionesBase
{
    public override async Task<UpsertEstacionesReply> UpsertEstaciones(UpsertEstacionesRequest request, ServerCallContext context)
    {
        if (!DateOnly.TryParseExact(request.Fecha, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "fecha debe tener formato yyyy-MM-dd."));
        if (request.Estaciones.Count == 0)
            throw new RpcException(new Status(StatusCode.InvalidArgument, "El lote no contiene estaciones."));

        var resumen = await ingesta.UpsertAsync(fecha, request.Estaciones, context.CancellationToken);

        return new UpsertEstacionesReply
        {
            EstacionesRecibidas = resumen.Recibidas,
            EstacionesCreadas = resumen.Creadas,
            EstacionesActualizadas = resumen.Actualizadas,
            PreciosGuardados = resumen.PreciosGuardados,
            CombustiblesDesconocidos = { resumen.CombustiblesDesconocidos }
        };
    }

    public override async Task<GetEstadoIngestaReply> GetEstadoIngesta(GetEstadoIngestaRequest request, ServerCallContext context)
    {
        var (ultimaFecha, total) = await ingesta.EstadoAsync(context.CancellationToken);
        return new GetEstadoIngestaReply
        {
            UltimaFechaPrecios = ultimaFecha?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "",
            TotalEstaciones = total
        };
    }
}
