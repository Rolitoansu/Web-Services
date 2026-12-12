using System.Security.Claims;
using MIW.WS.TrabajoFinal.Api.Data;
using MIW.WS.TrabajoFinal.Api.DTOs;
using Microsoft.EntityFrameworkCore;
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

        private readonly DataContext _context;

        public UsersController(SecurityService securityService, DataContext context)
        {
            _context = context;
            _securityService = securityService;
        }

        [HttpGet("me")]
        public ActionResult<UserDTO> GetMe()
        {
            if (CurrentUserId is not long id) return Unauthorized();

            return new UserDTO(id,
                User.FindFirstValue(ClaimTypes.Name) ?? string.Empty,
                User.FindFirstValue(ClaimTypes.Email) ?? string.Empty,
                User.FindFirstValue(ClaimTypes.Role) ?? string.Empty);
        }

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

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteUser(long id)
        {
            try
            {
                await _securityService.DeleteUserAsync(CurrentToken!, id);
                await _context.Favoritos.Where(f => f.UserId == id).ExecuteDeleteAsync();
                return NoContent();
            }
            catch (AuthServiceException ex)
            {
                return AuthError(ex);
            }
        }
    }
}
