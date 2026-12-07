using MIW.WS.TrabajoFinal.Web.Models;
using RestSharp;

namespace MIW.WS.TrabajoFinal.Web.Services
{
    public class GasStationsService : APIService
    {
        public const int PageSize = 12;

        public GasStationsService(IConfiguration configuration, IHttpContextAccessor httpContextAccessor)
            : base(configuration, httpContextAccessor) { }

        public Task<PagedResult<GasStation>> GetGasStationsAsync(GasStationsFilter filter, int limit = PageSize) =>
            GetAsync<PagedResult<GasStation>>("gas-stations",
                ("search", filter.Search), ("municipalityId", filter.MunicipalityId), ("fuelId", filter.FuelId),
                ("sort", filter.Sort), ("page", filter.Page), ("limit", limit));

        public Task<GasStationDetail> GetGasStationAsync(int id) => GetAsync<GasStationDetail>($"gas-stations/{id}");

        public async Task<int> CreateAsync(GasStationFormModel model)
        {
            var response = await SendAsync(Method.Post, "gas-stations", ToBody(model));
            var location = response.Headers?.FirstOrDefault(h => h.Name.Equals("Location", StringComparison.OrdinalIgnoreCase))?.Value?.ToString();
            return int.TryParse(location?.Split('/').Last(), out var id) ? id : 0;
        }

        public Task UpdateAsync(int id, GasStationFormModel model) => SendAsync(Method.Put, $"gas-stations/{id}", ToBody(model));

        public Task DeleteAsync(int id) => SendAsync(Method.Delete, $"gas-stations/{id}");

        private static object ToBody(GasStationFormModel m) => new
        {
            name = m.Name,
            address = m.Address,
            locality = m.Locality,
            postalCode = m.PostalCode,
            municipalityId = m.MunicipalityId,
            latitude = m.Latitude,
            longitude = m.Longitude,
            schedule = m.Schedule,
            margin = m.Margin,
            remission = m.Remission,
            saleType = m.SaleType,
            prices = m.Prices.Where(p => p.Price is > 0).Select(p => new { fuelId = p.FuelId, price = p.Price }).ToList()
        };
    }
}
