using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace MIW.WS.TrabajoFinal.Api.Controllers
{
    [ApiController]
    public abstract class ApiControllerBase : ControllerBase
    {
        /// <summary>Id del usuario autenticado (claim "sub" del token validado por Auth), o null.</summary>
        protected long? CurrentUserId =>
            long.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
    }
}
