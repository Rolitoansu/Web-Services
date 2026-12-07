namespace Carburo.Data.Api.Domain;

/// <summary>Margen de la carretera en el que está la estación (MITMA: D, I, N).</summary>
public enum Margen { Derecho, Izquierdo, NoAplica }

/// <summary>Remisión de datos al Ministerio (MITMA: dm = directa, om = otros medios).</summary>
public enum Remision { Dm, Om }

/// <summary>Tipo de venta (MITMA: P = pública, R = restringida a socios/cooperativistas).</summary>
public enum TipoVenta { Publica, Restringida }
