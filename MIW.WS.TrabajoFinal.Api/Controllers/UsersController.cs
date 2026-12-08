using System.Security.Claims;
using MIW.WS.TrabajoFinal.Api.DTOs;
using MIW.WS.TrabajoFinal.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MIW.WS.TrabajoFinal.Api.Controllers
{
    [Route("api/v1/users")]
    [Authorize]
    public class UsersController : ApiControllerBase
    {
        private readonly SecurityService _securityService;

        public UsersController(SecurityService securityService)
        {
            _securityService = securityService;
        }

        // GET: api/v1/users/me
        [HttpGet("me")]
        public ActionResult<UserDTO> GetMe()
        {
            if (CurrentUserId is not long id) return Unauthorized();

            return new UserDTO(id,
                User.FindFirstValue(ClaimTypes.Name) ?? string.Empty,
                User.FindFirstValue(ClaimTypes.Email) ?? string.Empty,
                User.FindFirstValue(ClaimTypes.Role) ?? string.Empty);
        }

        // GET: api/v1/users?page=1&limit=20&search=&role=
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<PagedResultDTO<AdminUserDTO>>> GetUsers(
            [FromQuery] string? search, [FromQuery] string? role,
            [FromQuery] int page = 1, [FromQuery] int limit = 20)
        {
            try
            {
                var result = await _securityService.ListUsersAsync(CurrentToken!, page, limit, search, role);
                return new PagedResultDTO<AdminUserDTO>(
                    result.Items.Select(u => new AdminUserDTO(u.Id, u.Name, u.Email, u.Role, u.CreatedAt)),
                    result.Page, result.Limit, result.TotalItems, result.TotalPages);
            }
            catch (AuthServiceException ex)
            {
                return AuthError(ex);
            }
        }

        // PATCH: api/v1/users/5/role
        [HttpPatch("{id}/role")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<AdminUserDTO>> ChangeRole(long id, ChangeRoleRequestDTO request)
        {
            try
            {
                var u = await _securityService.ChangeRoleAsync(CurrentToken!, id, request.Role);
                return new AdminUserDTO(u.Id, u.Name, u.Email, u.Role, u.CreatedAt);
            }
            catch (AuthServiceException ex)
            {
                return AuthError(ex);
            }
        }

        // DELETE: api/v1/users/5
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteUser(long id)
        {
            try
            {
                await _securityService.DeleteUserAsync(CurrentToken!, id);
                return NoContent();
            }
            catch (AuthServiceException ex)
            {
                return AuthError(ex);
            }
        }
    }
}
