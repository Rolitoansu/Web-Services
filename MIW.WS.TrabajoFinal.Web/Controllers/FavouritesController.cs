using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MIW.WS.TrabajoFinal.Web.Models;
using MIW.WS.TrabajoFinal.Web.Services;

namespace MIW.WS.TrabajoFinal.Web.Controllers
{
    [Authorize]
    [Route("perfil/estaciones-de-servicio/favoritas")]
    public class FavouritesController : Controller
    {
        private readonly UsersService _usersService;

        public FavouritesController(UsersService usersService)
        {
            _usersService = usersService;
        }

        [HttpGet("")]
        public async Task<IActionResult> Index(string sort = "name-asc", int page = 1)
        {
            if (sort is not ("name-asc" or "name-desc" or "added-desc" or "added-asc")) sort = "name-asc";
            return View(new FavouritesViewModel
            {
                Sort = sort,
                Result = await _usersService.GetFavouritesAsync(sort, Math.Max(page, 1))
            });
        }

        /// <summary>Añade o quita una favorita (botón del corazón) y vuelve a la página de origen.</summary>
        [HttpPost("{gasStationId:int}")]
        public async Task<IActionResult> Toggle(int gasStationId, bool isFavourite, string? returnUrl)
        {
            if (isFavourite)
            {
                try { await _usersService.RemoveFavouriteAsync(gasStationId); }
                catch (BackendException ex) when (ex.StatusCode == 404) { }
            }
            else
            {
                await _usersService.AddFavouriteAsync(gasStationId);
            }

            return Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl) : RedirectToAction(nameof(Index));
        }
    }
}
