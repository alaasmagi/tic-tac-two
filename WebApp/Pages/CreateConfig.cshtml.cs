using Base.Authorization;
using Base.Contracts.Authorization;
using Contracts.Application;
using DTO.Web;
using DTO.Web.Mappers;
using GameBrain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace WebApp.Pages;

[RequirePermission("configurations", Actions.Create)]
public class CreateConfig : PageModel
{
    private readonly IConfigurationService _configurationService;
    private readonly ConfigurationDtoMapper _configurationMapper;
    private readonly ICurrentUser _currentUser;
    
    public string Message { get; set; } = String.Empty;
    public GameConfig AddConfig { get; set; } = default!;
    public CreateConfig(IConfigurationService configurationService, ConfigurationDtoMapper configurationMapper, ICurrentUser currentUser)
    {
        _currentUser = currentUser;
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
        var userId = _currentUser.Id;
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
            new GameConfig().RelocatePiecesAfterMoves,
            string.Empty);

        var created = await _configurationService.CreateOwnedAsync(_configurationMapper.Map(configuration)!, userId);
        if (!created.Successful)
        {
            return OnGet(created.Error!.Message);
        }
        
        return RedirectToPage("ShowGames", new { message = "Configuration created successfully" });
    }
}
