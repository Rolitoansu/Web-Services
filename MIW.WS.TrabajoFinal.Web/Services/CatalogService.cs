using MIW.WS.TrabajoFinal.Web.Models;
using RestSharp;

namespace MIW.WS.TrabajoFinal.Web.Services
{
    /// <summary>Municipios y combustibles.</summary>
    public class CatalogService : APIService
    {
        public CatalogService(IConfiguration configuration, IHttpContextAccessor httpContextAccessor)
            : base(configuration, httpContextAccessor) { }

        public Task<PagedResult<Municipality>> GetMunicipalitiesAsync(string? search = null, int page = 1, int limit = 100) =>
            GetAsync<PagedResult<Municipality>>("municipalities", ("search", search), ("sort", "name-asc"), ("page", page), ("limit", limit));

        /// <summary>Todos los municipios (para los desplegables), recorriendo las páginas.</summary>
        public async Task<List<Municipality>> GetAllMunicipalitiesAsync()
        {
            var all = new List<Municipality>();
            for (var page = 1; ; page++)
            {
                var result = await GetMunicipalitiesAsync(page: page);
                all.AddRange(result.Items);
                if (page >= result.TotalPages) return all;
            }
        }

        public async Task<List<Fuel>> GetFuelsAsync() =>
            (await GetAsync<PagedResult<Fuel>>("fuels", ("sort", "name-asc"), ("limit", 100))).Items;

        public Task CreateMunicipalityAsync(string name) => SendAsync(Method.Post, "municipalities", new { name });

        public Task UpdateMunicipalityAsync(int id, string name) => SendAsync(Method.Patch, $"municipalities/{id}", new { name });

        public Task DeleteMunicipalityAsync(int id) => SendAsync(Method.Delete, $"municipalities/{id}");
    }
}
