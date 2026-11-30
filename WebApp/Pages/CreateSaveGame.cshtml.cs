using Contracts.Application;
using DTO.Web;
using DTO.Web.Mappers;
using GameBrain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace WebApp.Pages;

public class CreateSaveGame : PageModel
{
    private readonly IGameService _gameService;
    private readonly IConfigurationService _configurationService;
    private readonly IAppUserService _appUserService;
    private readonly GameEngine _gameEngine;
    private readonly GameDtoMapper _gameMapper;
    private readonly ConfigurationDtoMapper _configurationMapper;
    
    public List<ConfigurationDto> Configurations { get; set; } = [];
    public string Username { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public CreateSaveGame(IGameService gameService, IConfigurationService configurationService,
        IAppUserService appUserService, GameEngine gameEngine, GameDtoMapper gameMapper,
        ConfigurationDtoMapper configurationMapper)
    {
        _gameService = gameService;
        _configurationService = configurationService;
        _appUserService = appUserService;
        _gameEngine = gameEngine;
        _gameMapper = gameMapper;
        _configurationMapper = configurationMapper;
    }
    
    public async Task<IActionResult> OnGetAsync(string message)
    {
        var userId = CurrentUser.GetUserId(HttpContext.Session);
        if (userId == null)
        {
            return RedirectToPage("Index");
        }

        Username = CurrentUser.GetUsername(HttpContext.Session);
        Message = message;
        var configurations = await _configurationService.GetAllVisibleAsync(userId.Value);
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
        var userId = CurrentUser.GetUserId(HttpContext.Session);
        if (userId == null)
        {
            return RedirectToPage("Index");
        }

        EGameMode gameMode = (EGameMode)int.Parse(GameModeInput);
        if (!TryParseDifficulty(PlayerXDifficultyInput, out var playerXDifficulty) ||
            !TryParseDifficulty(PlayerODifficultyInput, out var playerODifficulty))
        {
            return RedirectToPage("CreateSaveGame", new { message = "Invalid difficulty" });
        }

        var configuration = await _configurationService.GetByIdAsync(ConfigurationId);
        if (!configuration.Successful ||
            (!configuration.Value!.IsBuiltIn && configuration.Value.OwnerUserId != userId))
        {
            return RedirectToPage("CreateSaveGame", new { message = "Invalid configuration" });
        }

        Guid? playerOUserId = null;
        if (gameMode == EGameMode.PlayerVsPlayer)
        {
            // TODO(keycloak): the second player is picked by display name until real accounts exist.
            var playerO = await _appUserService.UpsertByDisplayNameAsync(PlayerB);
            if (!playerO.Successful)
            {
                return RedirectToPage("CreateSaveGame", new { message = "Invalid Player B name" });
            }

            playerOUserId = playerO.Value!.Id;
        }

        var gameState = _gameEngine.CreateInitialState(configuration.Value.ToGameConfig());
        var game = new GameDto(
            Guid.NewGuid(),
            $"{PlayerA}_{PlayerB}_{gameMode}_{configuration.Value.Name}_" +
            DateTime.Now.ToString("yyyy-MM-ddTHH-mm-ss"),
            configuration.Value.Id,
            gameMode == EGameMode.AiVsAi ? null : userId,
            playerOUserId,
            gameMode == EGameMode.AiVsAi ? playerXDifficulty : null,
            gameMode is EGameMode.PlayerVsAi or EGameMode.AiVsAi ? playerODifficulty : null,
            gameState.CurrentStatus,
            gameState,
            string.Empty,
            DateTime.UtcNow);

        var created = await _gameService.CreateAsync(_gameMapper.Map(game)!, userId.Value);
        if (!created.Successful)
        {
            return RedirectToPage("CreateSaveGame", new { message = created.Error!.Message });
        }

        HttpContext.Session.SetString("GameId", created.Value!.Id.ToString());
        return RedirectToPage("GameBoard", new { message = "Game created successfully" });
    }

    private static bool TryParseDifficulty(string input, out EAiDifficulty difficulty) =>
        Enum.TryParse(input, out difficulty) && Enum.IsDefined(difficulty);
}
