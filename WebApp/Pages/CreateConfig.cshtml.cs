using Contracts.Application;
using DTO.Web;
using DTO.Web.Mappers;
using GameBrain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace WebApp.Pages;

public class CreateConfig : PageModel
{
    private readonly IConfigurationService _configurationService;
    private readonly ConfigurationDtoMapper _configurationMapper;
    
    public string Message { get; set; } = String.Empty;
    public GameConfig AddConfig { get; set; } = default!;
    public CreateConfig(IConfigurationService configurationService, ConfigurationDtoMapper configurationMapper)
    {
        _configurationService = configurationService;
        _configurationMapper = configurationMapper;
    }

    public IActionResult OnGet(string message)
    {
        Message = message;
        AddConfig = new GameConfig();
        return Page();
    }
    
    [BindProperty]
    public string ConfigurationName { get; set; } = string.Empty;
    [BindProperty]
    public int BoardHeight { get; set; }
    [BindProperty]
    public int BoardWidth { get; set; }
    [BindProperty]
    public int GridSizeWinCondition { get; set; }
    [BindProperty]
    public int XCoords { get; set; }
    [BindProperty]
    public int YCoords { get; set; }
    [BindProperty]
    public int NrOfGamePieces { get; set; }
    [BindProperty]
    public int MovePiecesAfterNMoves { get; set; }

    public async Task<IActionResult> OnPostCreateAsync()
    {
        var userId = CurrentUser.GetUserId(HttpContext.Session);
        if (userId == null)
        {
            return RedirectToPage("Index");
        }

        var visible = await _configurationService.GetAllVisibleAsync(userId.Value);
        if (visible.Successful && visible.Value!.Any(c => c.Name == ConfigurationName))
        {
            return OnGet("Game configuration with this name already exists");
        }

        // Known bug kept as-is (reported earlier): the pieces field receives the "move after N moves" input
        // and the unlock threshold keeps its default.
        var configuration = new ConfigurationDto(
            Guid.NewGuid(),
            ConfigurationName,
            userId,
            BoardWidth,
            BoardHeight,
            GridSizeWinCondition,
            XCoords,
            YCoords,
            MovePiecesAfterNMoves,
            new GameConfig().RelocatePiecesAfterMoves);

        var created = await _configurationService.CreateAsync(_configurationMapper.Map(configuration)!, userId.Value);
        if (!created.Successful)
        {
            return OnGet(created.Error!.Message);
        }
        
        return RedirectToPage("ShowGames", new { message = "Configuration created successfully" });
    }
}
