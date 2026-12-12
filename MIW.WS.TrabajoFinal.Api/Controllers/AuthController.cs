using MIW.WS.TrabajoFinal.Api.DTOs;
using MIW.WS.TrabajoFinal.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MIW.WS.TrabajoFinal.Api.Controllers
{
    [Route("api/v1/auth")]
    [AllowAnonymous]
    public class AuthController : ApiControllerBase
    {
        private readonly SecurityService _securityService;

        public AuthController(SecurityService securityService)
        {
            _securityService = securityService;
        }

        [HttpPost("login")]
        public async Task<ActionResult<TokenDTO>> Login(LoginRequestDTO request)
        {
            try
            {
                var token = await _securityService.LoginAsync(request.Email, request.Password);
                Response.Headers.CacheControl = "no-store";
                return new TokenDTO(token.AccessToken, token.TokenType, token.ExpiresIn);
            }
            catch (AuthServiceException ex)
            {
                return AuthError(ex);
            }
        }

        [HttpPost("register")]
        public async Task<ActionResult<AdminUserDTO>> Register(RegisterRequestDTO request)
        {
            try
            {
                var user = await _securityService.RegisterAsync(request.Name.Trim(), request.Email.Trim(), request.Password);
                return StatusCode(StatusCodes.Status201Created,
                    new AdminUserDTO(user.Id, user.Name, user.Email, user.Role, user.CreatedAt));
            }
            catch (AuthServiceException ex)
            {
                return AuthError(ex);
            }
        }
    }
}
