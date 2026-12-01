using Base.Authorization;
using Base.Contracts.Authorization;
using Contracts.Application;
using DTO.Web;
using DTO.Web.Mappers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace WebApp.Pages;

public class ViewConfigurations : PageModel
{
    private readonly IConfigurationService _configurationService;
    private readonly ConfigurationDtoMapper _configurationMapper;
    private readonly ICurrentUser _currentUser;
    public List<ConfigurationDto> Configurations { get; set; } = new List<ConfigurationDto>();
    public string Message { get; set; } = string.Empty;
    
    public ViewConfigurations(IConfigurationService configurationService, ConfigurationDtoMapper configurationMapper, ICurrentUser currentUser)
    {
        _currentUser = currentUser;
        _configurationService = configurationService;
        _configurationMapper = configurationMapper;
    }
    
    public async Task<IActionResult> OnGetAsync(string message)
    {
        var userId = _currentUser.Id;
        Message = message;
        var configurations = await _configurationService.GetAllVisibleAsync(userId);
        Configurations = configurations.Successful ? _configurationMapper.Map(configurations.Value)!.ToList() : [];
        return Page();
    }

    [BindProperty]
    public Guid DeleteConfigurationId { get; set; }
    [BindProperty]
    public string DeleteConfigurationVersion { get; set; } = string.Empty;
    public async Task<IActionResult> OnPostDeleteAsync()
    {
        var userId = _currentUser.Id;
        if (!_currentUser.HasPermission("configurations", Actions.Delete))
        {
            return await OnGetAsync("You are not allowed to delete configurations");
        }

        var removed = await _configurationService.RemoveOwnedAsync(DeleteConfigurationId, userId, DeleteConfigurationVersion);
        return await OnGetAsync(removed.Successful
            ? "Configuration deleted successfully"
            : $"Configuration was not deleted: {removed.Error!.Message}");
    }
}
