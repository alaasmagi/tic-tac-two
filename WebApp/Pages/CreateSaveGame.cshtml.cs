using Base.Authorization;
using Base.Contracts.Authorization;
using Contracts.Application;
using DTO.Web;
using DTO.Web.Mappers;
using GameBrain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace WebApp.Pages;

[RequirePermission("games", Actions.Create)]
public class CreateSaveGame : PageModel
{
    private readonly IGameService _gameService;
    private readonly IConfigurationService _configurationService;
    private readonly CreateGameRequestDtoMapper _createMapper;
    private readonly ConfigurationDtoMapper _configurationMapper;
    private readonly ICurrentUser _currentUser;
    
    public List<ConfigurationDto> Configurations { get; set; } = [];
    public string Username { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public CreateSaveGame(IGameService gameService, IConfigurationService configurationService,
        CreateGameRequestDtoMapper createMapper,
        ConfigurationDtoMapper configurationMapper, ICurrentUser currentUser)
    {
        _currentUser = currentUser;
        _gameService = gameService;
        _configurationService = configurationService;
        _createMapper = createMapper;
        _configurationMapper = configurationMapper;
    }
    
    public async Task<IActionResult> OnGetAsync(string message)
    {
        var userId = _currentUser.Id;
        Username = _currentUser.Name ?? string.Empty;
        Message = message;
        var configurations = await _configurationService.GetAllVisibleAsync(userId);
        Configurations = configurations.Successful ? _configurationMapper.Map(configurations.Value)!.ToList() : [];
        return Page();
    }

    
    [BindProperty]
    public string GameModeInput { get; set; } = string.Empty;
    [BindProperty]
    public string PlayerA { get; set; } = string.Empty;
    [BindProperty]
    public string PlayerB { get; set; } = string.Empty;
    [BindProperty]
    public Guid ConfigurationId { get; set; }
    [BindProperty]
    public string PlayerXDifficultyInput { get; set; } = string.Empty;
    [BindProperty]
    public string PlayerODifficultyInput { get; set; } = string.Empty;
    public async Task<IActionResult> OnPostCreateAsync()
    {
        var userId = _currentUser.Id;
        EGameMode gameMode = (EGameMode)int.Parse(GameModeInput);
        if (!TryParseDifficulty(PlayerXDifficultyInput, out var playerXDifficulty) ||
            !TryParseDifficulty(PlayerODifficultyInput, out var playerODifficulty))
        {
            return RedirectToPage("CreateSaveGame", new { message = "Invalid difficulty" });
        }

        var configuration = await _configurationService.GetVisibleAsync(ConfigurationId, userId);
        if (!configuration.Successful)
        {
            return RedirectToPage("CreateSaveGame", new { message = "Invalid configuration" });
        }

        var request = new CreateGameRequestDto(
            $"{PlayerA}_{PlayerB}_{gameMode}_{configuration.Value!.Name}_" + DateTime.Now.ToString("yyyy-MM-ddTHH-mm-ss"),
            ConfigurationId,
            gameMode,
            playerXDifficulty,
            playerODifficulty);
        var created = await _gameService.StartAsync(_createMapper.Map(request)!, userId);
        if (!created.Successful)
        {
            return RedirectToPage("CreateSaveGame", new { message = created.Error!.Message });
        }

        HttpContext.Session.SetString("GameId", created.Value!.Game.Id.ToString());
        return RedirectToPage("GameBoard", new { message = "Game created successfully" });
    }

    private static bool TryParseDifficulty(string input, out EAiDifficulty difficulty) =>
        Enum.TryParse(input, out difficulty) && Enum.IsDefined(difficulty);
}
