using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MIW.WS.TrabajoFinal.Web.Models;
using MIW.WS.TrabajoFinal.Web.Services;

namespace MIW.WS.TrabajoFinal.Web.Controllers
{
    [Authorize(Roles = "Admin")]
    [Route("admin")]
    public class AdminController : Controller
    {
        private const int PageSize = 15;
        private readonly AuthService _authService;
        private readonly CatalogService _catalogService;

        public AdminController(AuthService authService, CatalogService catalogService)
        {
            _authService = authService;
            _catalogService = catalogService;
        }

        // ===================== Usuarios (SOAP) =====================

        [HttpGet("usuarios")]
        public async Task<IActionResult> Users(string? search, string? role, int page = 1)
        {
            if (role is not ("User" or "Admin")) role = null;
            return View(new AdminUsersViewModel
            {
                Search = search,
                Role = role,
                Result = await _authService.ListUsersAsync(Math.Max(page, 1), PageSize, search, role)
            });
        }

        [HttpPost("usuarios/{id:long}/rol")]
        public async Task<IActionResult> ChangeRole(long id, string role, string? returnUrl)
        {
            await Ejecutar(() => _authService.ChangeRoleAsync(id, role), $"Rol actualizado a {role}.");
            return Volver(returnUrl, nameof(Users));
        }

        [HttpPost("usuarios/{id:long}/eliminar")]
        public async Task<IActionResult> DeleteUser(long id, string? returnUrl)
        {
            await Ejecutar(() => _authService.DeleteUserAsync(id), "Usuario eliminado.");
            return Volver(returnUrl, nameof(Users));
        }

        // ===================== Municipios (REST) =====================

        [HttpGet("municipios")]
        public async Task<IActionResult> Municipalities(string? search, int page = 1)
        {
            return View(new AdminMunicipalitiesViewModel
            {
                Search = search,
                Result = await _catalogService.GetMunicipalitiesAsync(search, Math.Max(page, 1), PageSize)
            });
        }

        [HttpPost("municipios")]
        public async Task<IActionResult> CreateMunicipality(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) TempData["Error"] = "El nombre del municipio es obligatorio.";
            else await Ejecutar(() => _catalogService.CreateMunicipalityAsync(name.Trim()), $"Municipio «{name.Trim()}» creado.");
            return RedirectToAction(nameof(Municipalities));
        }

        [HttpPost("municipios/{id:int}/editar")]
        public async Task<IActionResult> EditMunicipality(int id, string name, string? returnUrl)
        {
            if (string.IsNullOrWhiteSpace(name)) TempData["Error"] = "El nombre del municipio es obligatorio.";
            else await Ejecutar(() => _catalogService.UpdateMunicipalityAsync(id, name.Trim()), "Municipio actualizado.");
            return Volver(returnUrl, nameof(Municipalities));
        }

        [HttpPost("municipios/{id:int}/eliminar")]
        public async Task<IActionResult> DeleteMunicipality(int id, string? returnUrl)
        {
            await Ejecutar(() => _catalogService.DeleteMunicipalityAsync(id), "Municipio eliminado.");
            return Volver(returnUrl, nameof(Municipalities));
        }

        /// <summary>Ejecuta una operación y deja el resultado (o el error de negocio) para mostrarlo tras redirigir.</summary>
        private async Task Ejecutar(Func<Task> operacion, string exito)
        {
            try
            {
                await operacion();
                TempData["Success"] = exito;
            }
            catch (BackendException ex) when (ex.StatusCode is 400 or 404 or 409)
            {
                TempData["Error"] = ex.FullMessage;
            }
        }

        private IActionResult Volver(string? returnUrl, string accion) =>
            Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl) : RedirectToAction(accion);
    }
}
