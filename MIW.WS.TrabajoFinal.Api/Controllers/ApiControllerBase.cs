using System.Security.Claims;
using MIW.WS.TrabajoFinal.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace MIW.WS.TrabajoFinal.Api.Controllers
{
    [ApiController]
    public abstract class ApiControllerBase : ControllerBase
    {
        protected long? CurrentUserId =>
            long.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

        protected string? CurrentToken =>
            Request.Headers.Authorization.FirstOrDefault()?.Split(" ").Last();

        protected ActionResult AuthError(AuthServiceException ex) =>
            Problem(detail: ex.Message, statusCode: ex.StatusCode);
    }
}
