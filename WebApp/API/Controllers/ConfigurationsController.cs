using Base.Authorization;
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

/// <summary>Built-in and own configurations. Reading needs only a valid token; changes need a permission and ownership.</summary>
[ApiController]
[Route("api/v1/configurations")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
[EnableRateLimiting(ApiConfiguration.RateLimitPolicy)]
public class ConfigurationsController(
    IConfigurationService configurationService,
    ICurrentUser currentUser,
    ConfigurationDtoMapper configurationMapper,
    ConfigurationRequestDtoMapper requestMapper) : ControllerBase
{
    private const string Module = "configurations";

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ConfigurationDto>>> GetAll()
    {
        var configurations = await configurationService.GetAllVisibleAsync(currentUser.Id);
        return configurations.Successful
            ? configurationMapper.Map(configurations.Value)!.ToList()
            : this.FromError(configurations.Error!);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ConfigurationDto>> Get(Guid id)
    {
        var configuration = await configurationService.GetVisibleAsync(id, currentUser.Id);
        return configuration.Successful
            ? configurationMapper.Map(configuration.Value)!
            : this.FromError(configuration.Error!);
    }

    [HttpPost]
    [RequirePermission(Module, Actions.Create)]
    public async Task<ActionResult<ConfigurationDto>> Create(ConfigurationRequestDto request)
    {
        var created = await configurationService.CreateOwnedAsync(requestMapper.Map(request)!, currentUser.Id);
        return created.Successful
            ? CreatedAtAction(nameof(Get), new { id = created.Value!.Id }, configurationMapper.Map(created.Value))
            : this.FromError(created.Error!);
    }

    [HttpPut("{id:guid}")]
    [RequirePermission(Module, Actions.Edit)]
    public async Task<ActionResult<ConfigurationDto>> Update(Guid id, ConfigurationRequestDto request,
        [FromHeader(Name = "If-Match")] string? ifMatch)
    {
        var updated = await configurationService.UpdateOwnedAsync(id, requestMapper.Map(request)!, currentUser.Id,
            ProblemResults.Version(ifMatch));
        return updated.Successful ? configurationMapper.Map(updated.Value)! : this.FromError(updated.Error!);
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission(Module, Actions.Delete)]
    public async Task<IActionResult> Delete(Guid id, [FromHeader(Name = "If-Match")] string? ifMatch)
    {
        var removed = await configurationService.RemoveOwnedAsync(id, currentUser.Id, ProblemResults.Version(ifMatch));
        return removed.Successful ? NoContent() : this.FromError(removed.Error!);
    }
}
