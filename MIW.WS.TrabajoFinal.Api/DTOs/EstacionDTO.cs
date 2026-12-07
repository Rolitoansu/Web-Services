namespace MIW.WS.TrabajoFinal.Api.DTOs
{
    public record EstacionDTO(int EstacionDeServicioId, int ExtCode, string Rotulo, string Direccion, string Localidad,
        string CodigoPostal, int MunicipioId, string MunicipioNombre, double Latitud, double Longitud, string Horario);

    public record PrecioDTO(string Combustible, decimal Precio, DateOnly Fecha);

    public record DetailedEstacionDTO(int EstacionDeServicioId, int ExtCode, string Rotulo, string Direccion, string Localidad,
        string CodigoPostal, int MunicipioId, string MunicipioNombre, double Latitud, double Longitud, string Horario,
        string Margen, string Remision, string TipoVenta, DateTime UltimaActualizacion, List<PrecioDTO> Precios);
}
