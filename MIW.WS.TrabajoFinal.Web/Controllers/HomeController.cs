using Microsoft.AspNetCore.Mvc;
using MIW.WS.TrabajoFinal.Web.Models;
using MIW.WS.TrabajoFinal.Web.Services;

namespace MIW.WS.TrabajoFinal.Web.Controllers
{
    public class HomeController : Controller
    {
        // Combustibles destacados en la portada
        private static readonly string[] Destacados = ["GOA", "G95E5"];

        private readonly GasStationsService _gasStationsService;
        private readonly CatalogService _catalogService;
        private readonly UsersService _usersService;

        public HomeController(GasStationsService gasStationsService, CatalogService catalogService, UsersService usersService)
        {
            _gasStationsService = gasStationsService;
            _catalogService = catalogService;
            _usersService = usersService;
        }

        [HttpGet("")]
        public async Task<IActionResult> Index()
        {
            var model = new HomeViewModel();
            var fuels = await _catalogService.GetFuelsAsync();

            foreach (var code in Destacados)
            {
                var fuel = fuels.FirstOrDefault(f => f.Code == code);
                if (fuel is null) continue;
                var cheapest = await _gasStationsService.GetGasStationsAsync(
                    new GasStationsFilter { FuelId = fuel.Id, Sort = "price-asc" }, limit: 3);
                model.Cheapest.Add((fuel, cheapest.Items));
            }

            model.TotalStations = (await _gasStationsService.GetGasStationsAsync(new GasStationsFilter(), limit: 1)).TotalItems;
            model.TotalMunicipalities = (await _catalogService.GetMunicipalitiesAsync(limit: 1)).TotalItems;
            if (User.Identity?.IsAuthenticated == true)
                model.FavouriteIds = await _usersService.GetFavouriteIdsAsync();

            return View(model);
        }

        // Sin verbo: la página de error se reejecuta con el método de la petición original (también POST)
        [Route("error/{statusCode:int?}")]
        [IgnoreAntiforgeryToken]
        public IActionResult Error(int? statusCode)
        {
            var code = statusCode ?? 500;
            return View(new ErrorViewModel
            {
                StatusCode = code,
                Title = code switch { 404 => "Página no encontrada", 403 => "Acceso denegado", _ => "Algo ha salido mal" },
                Description = code switch
                {
                    404 => "La página que buscas no existe o ha cambiado de dirección.",
                    403 => "No tienes permiso para acceder a esta página.",
                    _ => "Se ha producido un error inesperado. Inténtalo de nuevo más tarde."
                }
            });
        }
    }
}
