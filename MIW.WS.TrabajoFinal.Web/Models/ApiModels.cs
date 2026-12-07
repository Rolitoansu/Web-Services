namespace MIW.WS.TrabajoFinal.Web.Models
{
    // Representaciones de las respuestas del Api REST (MIW.WS.TrabajoFinal.Api).

    public record PagedResult<T>(List<T> Items, int Page, int Limit, int TotalItems, int TotalPages);

    public record MunicipalityRef(int Id, string Name);

    public record GasStation(int Id, string Name, string Address, string Locality, string PostalCode,
        MunicipalityRef Municipality, double Latitude, double Longitude, string Schedule, decimal? Price);

    public record GasStationPrice(int FuelId, string FuelCode, string FuelName, decimal Price, DateOnly Date);

    public record GasStationDetail(int Id, int? ExtCode, string Name, string Address, string Locality, string PostalCode,
        MunicipalityRef Municipality, double Latitude, double Longitude, string Schedule,
        string Margin, string Remission, string SaleType, DateTime LastUpdate, List<GasStationPrice> Prices);

    public record FavouriteGasStation(GasStation GasStation, DateTime AddedAt);

    public record Municipality(int Id, string Name, int GasStationCount);

    public record Fuel(int Id, string Code, string Name);

    public record CurrentUser(long Id, string Name, string Email, string Role);

    /// <summary>Error devuelto por el backend (ProblemDetails o fault SOAP).</summary>
    public class BackendException : Exception
    {
        public int StatusCode { get; }
        public Dictionary<string, string[]> Errors { get; }

        public BackendException(int statusCode, string message, Dictionary<string, string[]>? errors = null) : base(message)
        {
            StatusCode = statusCode;
            Errors = errors ?? new();
        }

        /// <summary>Mensaje completo con los errores de validación por campo.</summary>
        public string FullMessage => Errors.Count == 0
            ? Message
            : Message + " " + string.Join(" ", Errors.SelectMany(e => e.Value));
    }
}
