using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using MIW.WS.TrabajoFinal.Web.Models;
using MIW.WS.TrabajoFinal.Web.Services;

namespace MIW.WS.TrabajoFinal.Web.Controllers
{
    public class AuthController : Controller
    {
        private readonly AuthService _authService;

        public AuthController(AuthService authService)
        {
            _authService = authService;
        }

        [HttpGet("login")]
        public IActionResult Login(string? returnUrl, bool expired = false, bool registered = false)
        {
            if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
            ViewBag.Expired = expired;
            ViewBag.Registered = registered;
            return View(new LogInModel { ReturnUrl = returnUrl });
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login(LogInModel model)
        {
            if (!ModelState.IsValid) return View(model);

            try
            {
                var token = await _authService.LoginAsync(model.Email, model.Password);
                await SignInAsync(token.AccessToken, token.ExpiresIn);
            }
            catch (BackendException ex)
            {
                ModelState.AddModelError(string.Empty, ex.StatusCode == 401 ? "Correo o contraseña incorrectos." : ex.Message);
                return View(model);
            }

            return Url.IsLocalUrl(model.ReturnUrl) ? Redirect(model.ReturnUrl) : RedirectToAction("Index", "Home");
        }

        [HttpGet("registro")]
        public IActionResult SignUp()
        {
            if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
            return View(new SignUpModel());
        }

        [HttpPost("registro")]
        public async Task<IActionResult> SignUp(SignUpModel model)
        {
            if (!ModelState.IsValid) return View(model);

            try
            {
                await _authService.RegisterAsync(model.Name.Trim(), model.Email.Trim(), model.Password);
                // Tras registrarse, inicia sesión directamente
                var token = await _authService.LoginAsync(model.Email.Trim(), model.Password);
                await SignInAsync(token.AccessToken, token.ExpiresIn);
            }
            catch (BackendException ex)
            {
                ModelState.AddModelError(ex.StatusCode == 409 ? nameof(model.Email) : string.Empty, ex.Message);
                return View(model);
            }

            TempData["Success"] = $"¡Bienvenido, {model.Name.Trim()}! Tu cuenta se ha creado correctamente.";
            return RedirectToAction("Index", "Home");
        }

        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction(nameof(Login), new { });
        }

        /// <summary>
        /// Crea la cookie de sesión con los datos del usuario (validados por Auth) y el JWT,
        /// que se reenvía al Api en cada llamada (claim "AccessToken", como en V2).
        /// </summary>
        private async Task SignInAsync(string accessToken, int expiresIn)
        {
            var info = await _authService.ValidateTokenAsync(accessToken);
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, info.Sub ?? string.Empty),
                new(ClaimTypes.Name, info.Name ?? string.Empty),
                new(ClaimTypes.Email, info.Email ?? string.Empty),
                new(ClaimTypes.Role, info.Role ?? "User"),
                new("AccessToken", accessToken)
            };
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity),
                new AuthenticationProperties
                {
                    // La sesión dura lo mismo que el token
                    ExpiresUtc = DateTimeOffset.UtcNow.AddSeconds(expiresIn),
                    IsPersistent = false
                });
        }
    }
}
