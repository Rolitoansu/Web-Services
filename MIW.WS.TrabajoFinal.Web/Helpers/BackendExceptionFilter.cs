using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using MIW.WS.TrabajoFinal.Web.Models;

namespace MIW.WS.TrabajoFinal.Web.Helpers
{
    /// <summary>
    /// Errores del backend que ningún controlador ha tratado:
    /// 401 → la sesión ya no es válida (token caducado, usuario borrado…): se cierra y se pide login.
    /// resto → página de error con un mensaje comprensible.
    /// </summary>
    public class BackendExceptionFilter : IAsyncExceptionFilter
    {
        public async Task OnExceptionAsync(ExceptionContext context)
        {
            if (context.Exception is not BackendException ex) return;

            if (ex.StatusCode == 401)
            {
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                var returnUrl = context.HttpContext.Request.Path + context.HttpContext.Request.QueryString;
                context.Result = new RedirectToActionResult("Login", "Auth", new { returnUrl, expired = true });
            }
            else
            {
                context.Result = new ViewResult
                {
                    ViewName = "Error",
                    StatusCode = ex.StatusCode,
                    ViewData = new Microsoft.AspNetCore.Mvc.ViewFeatures.ViewDataDictionary<ErrorViewModel>(
                        new Microsoft.AspNetCore.Mvc.ModelBinding.EmptyModelMetadataProvider(), context.ModelState)
                    {
                        Model = new ErrorViewModel
                        {
                            StatusCode = ex.StatusCode,
                            Title = ex.StatusCode switch
                            {
                                403 => "Acceso denegado",
                                404 => "No encontrado",
                                503 => "Servicio no disponible",
                                _ => "Algo ha salido mal"
                            },
                            Description = ex.FullMessage
                        }
                    }
                };
            }
            context.ExceptionHandled = true;
        }
    }
}
