using Base.Contracts.Authorization;
using Contracts.Application;
using DTO.Web;
using DTO.Web.Mappers;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WebApp.Configuration;

namespace WebApp.API.Controllers;

/// <summary>The signed-in user. Needs only a valid token, no permission.</summary>
[ApiController]
[Route("api/v1/me")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
[EnableRateLimiting(ApiConfiguration.RateLimitPolicy)]
public class MeController(IAppUserService appUserService, ICurrentUser currentUser, AppUserDtoMapper userMapper)
    : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<AppUserDto>> Get()
    {
        var user = await appUserService.GetByIdAsync(currentUser.Id);
        return user.Successful ? userMapper.Map(user.Value)! : this.FromError(user.Error!);
    }
}
