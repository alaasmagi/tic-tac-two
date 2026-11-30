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
    public List<ConfigurationDto> Configurations { get; set; } = new List<ConfigurationDto>();
    public string Message { get; set; } = string.Empty;
    
    public ViewConfigurations(IConfigurationService configurationService, ConfigurationDtoMapper configurationMapper)
    {
        _configurationService = configurationService;
        _configurationMapper = configurationMapper;
    }
    
    public async Task<IActionResult> OnGetAsync(string message)
    {
        var userId = CurrentUser.GetUserId(HttpContext.Session);
        if (userId == null)
        {
            return RedirectToPage("Index");
        }

        Message = message;
        var configurations = await _configurationService.GetAllVisibleAsync(userId.Value);
        Configurations = configurations.Successful ? _configurationMapper.Map(configurations.Value)!.ToList() : [];
        return Page();
    }

    [BindProperty]
    public Guid DeleteConfigurationId { get; set; }
    public async Task<IActionResult> OnPostDeleteAsync()
    {
        var userId = CurrentUser.GetUserId(HttpContext.Session);
        if (userId == null)
        {
            return RedirectToPage("Index");
        }

        var removed = await _configurationService.RemoveOwnedAsync(DeleteConfigurationId, userId.Value);
        return await OnGetAsync(removed.Successful
            ? "Configuration deleted successfully"
            : $"Configuration was not deleted: {removed.Error!.Message}");
    }
}
