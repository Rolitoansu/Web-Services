using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MIW.WS.TrabajoFinal.Web.Services;

namespace MIW.WS.TrabajoFinal.Web.Controllers
{
    [Authorize]
    [Route("perfil")]
    public class ProfileController : Controller
    {
        private readonly UsersService _usersService;

        public ProfileController(UsersService usersService)
        {
            _usersService = usersService;
        }

        [HttpGet("")]
        public async Task<IActionResult> Index()
        {
            ViewBag.FavouriteCount = (await _usersService.GetFavouritesAsync(limit: 1)).TotalItems;
            return View(await _usersService.GetMeAsync());
        }
    }
}
