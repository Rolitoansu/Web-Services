using MIW.WS.TrabajoFinal.Web.Models;
using RestSharp;

namespace MIW.WS.TrabajoFinal.Web.Services
{
    /// <summary>Datos y favoritos del usuario autenticado.</summary>
    public class UsersService : APIService
    {
        private const string Favourites = "users/favourites/gas-stations";

        public UsersService(IConfiguration configuration, IHttpContextAccessor httpContextAccessor)
            : base(configuration, httpContextAccessor) { }

        public Task<CurrentUser> GetMeAsync() => GetAsync<CurrentUser>("users/me");

        public Task<PagedResult<FavouriteGasStation>> GetFavouritesAsync(string sort = "name-asc", int page = 1, int limit = 12) =>
            GetAsync<PagedResult<FavouriteGasStation>>(Favourites, ("sort", sort), ("page", page), ("limit", limit));

        /// <summary>Ids de todas las favoritas, para pintar los corazones en los listados.</summary>
        public async Task<HashSet<int>> GetFavouriteIdsAsync()
        {
            var ids = new HashSet<int>();
            for (var page = 1; ; page++)
            {
                var result = await GetFavouritesAsync(page: page, limit: 100);
                ids.UnionWith(result.Items.Select(f => f.GasStation.Id));
                if (page >= result.TotalPages) return ids;
            }
        }

        public Task AddFavouriteAsync(int gasStationId) => SendAsync(Method.Post, $"{Favourites}/{gasStationId}");

        public Task RemoveFavouriteAsync(int gasStationId) => SendAsync(Method.Delete, $"{Favourites}/{gasStationId}");
    }
}
