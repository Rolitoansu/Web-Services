using System.Security.Claims;
using MIW.WS.TrabajoFinal.Api.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MIW.WS.TrabajoFinal.Api.Controllers
{
    [Route("api/v1/users")]
    [Authorize]
    public class UsersController : ApiControllerBase
    {
        // GET: api/v1/users/me  → datos del usuario del token (los proporciona Auth al validarlo)
        [HttpGet("me")]
        public ActionResult<UserDTO> GetMe()
        {
            if (CurrentUserId is not long id) return Unauthorized();

            return new UserDTO(id,
                User.FindFirstValue(ClaimTypes.Name) ?? string.Empty,
                User.FindFirstValue(ClaimTypes.Email) ?? string.Empty,
                User.FindFirstValue(ClaimTypes.Role) ?? string.Empty);
        }
    }
}
