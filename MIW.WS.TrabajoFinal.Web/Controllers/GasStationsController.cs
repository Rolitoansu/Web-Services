using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MIW.WS.TrabajoFinal.Web.Models;
using MIW.WS.TrabajoFinal.Web.Services;

namespace MIW.WS.TrabajoFinal.Web.Controllers
{
    [Route("estaciones-de-servicio")]
    public class GasStationsController : Controller
    {
        private readonly GasStationsService _gasStationsService;
        private readonly CatalogService _catalogService;
        private readonly UsersService _usersService;

        public GasStationsController(GasStationsService gasStationsService, CatalogService catalogService, UsersService usersService)
        {
            _gasStationsService = gasStationsService;
            _catalogService = catalogService;
            _usersService = usersService;
        }

        // GET: /estaciones-de-servicio?search=&municipalityId=&fuelId=&sort=&page=
        [HttpGet("")]
        public async Task<IActionResult> Index([FromQuery] GasStationsFilter filter)
        {
            // Ordenar por precio solo tiene sentido con un combustible elegido
            if (filter.Sort.StartsWith("price") && filter.FuelId is null) filter.Sort = "name-asc";
            if (filter.Page < 1) filter.Page = 1;

            var model = new GasStationsViewModel
            {
                Filter = filter,
                Municipalities = await _catalogService.GetAllMunicipalitiesAsync(),
                Fuels = await _catalogService.GetFuelsAsync()
            };
            try
            {
                model.Result = await _gasStationsService.GetGasStationsAsync(filter);
            }
            catch (BackendException ex) when (ex.StatusCode == 400)
            {
                model.Error = ex.FullMessage;
            }
            if (User.Identity?.IsAuthenticated == true)
                model.FavouriteIds = await _usersService.GetFavouriteIdsAsync();

            return View(model);
        }

        // GET: /estaciones-de-servicio/5
        [HttpGet("{id:int}")]
        public async Task<IActionResult> Details(int id)
        {
            var model = new GasStationDetailViewModel { Station = await _gasStationsService.GetGasStationAsync(id) };
            if (User.Identity?.IsAuthenticated == true)
                model.IsFavourite = (await _usersService.GetFavouriteIdsAsync()).Contains(id);
            return View(model);
        }

        // ===================== Administración =====================

        [HttpGet("nueva")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create()
        {
            var model = new GasStationFormModel();
            await PrepararFormularioAsync(model);
            return View("Form", model);
        }

        [HttpPost("nueva")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(GasStationFormModel model)
        {
            if (!ModelState.IsValid)
            {
                await PrepararFormularioAsync(model);
                return View("Form", model);
            }
            try
            {
                var id = await _gasStationsService.CreateAsync(model);
                TempData["Success"] = "Estación creada correctamente.";
                return id > 0 ? RedirectToAction(nameof(Details), new { id }) : RedirectToAction(nameof(Index));
            }
            catch (BackendException ex) when (ex.StatusCode is 400 or 409)
            {
                ModelState.AddModelError(string.Empty, ex.FullMessage);
                await PrepararFormularioAsync(model);
                return View("Form", model);
            }
        }

        [HttpGet("{id:int}/editar")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id)
        {
            var s = await _gasStationsService.GetGasStationAsync(id);
            var model = new GasStationFormModel
            {
                Id = s.Id, Name = s.Name, Address = s.Address, Locality = s.Locality, PostalCode = s.PostalCode,
                MunicipalityId = s.Municipality.Id, Latitude = s.Latitude, Longitude = s.Longitude, Schedule = s.Schedule,
                Margin = s.Margin, Remission = s.Remission, SaleType = s.SaleType
            };
            await PrepararFormularioAsync(model, s.Prices.ToDictionary(p => p.FuelId, p => p.Price));
            return View("Form", model);
        }

        [HttpPost("{id:int}/editar")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id, GasStationFormModel model)
        {
            model.Id = id;
            if (!ModelState.IsValid)
            {
                await PrepararFormularioAsync(model);
                return View("Form", model);
            }
            try
            {
                await _gasStationsService.UpdateAsync(id, model);
                TempData["Success"] = "Estación actualizada correctamente.";
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (BackendException ex) when (ex.StatusCode is 400 or 409)
            {
                ModelState.AddModelError(string.Empty, ex.FullMessage);
                await PrepararFormularioAsync(model);
                return View("Form", model);
            }
        }

        [HttpPost("{id:int}/eliminar")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            await _gasStationsService.DeleteAsync(id);
            TempData["Success"] = "Estación eliminada.";
            return RedirectToAction(nameof(Index));
        }

        /// <summary>Carga los municipios y la lista de combustibles (con los precios actuales al editar).</summary>
        private async Task PrepararFormularioAsync(GasStationFormModel model, Dictionary<int, decimal>? precios = null)
        {
            ViewBag.Municipalities = await _catalogService.GetAllMunicipalitiesAsync();
            var fuels = await _catalogService.GetFuelsAsync();
            var enviados = model.Prices.ToDictionary(p => p.FuelId, p => p.Price);
            model.Prices = fuels.Select(f => new FuelPriceInput
            {
                FuelId = f.Id,
                FuelName = f.Name,
                Price = enviados.TryGetValue(f.Id, out var p) ? p : precios?.GetValueOrDefault(f.Id)
            }).ToList();
        }
    }
}
