using DAL;
using Domain;
using GameBrain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace WebApp.Pages;

public class CreateSaveGame : PageModel
{
    private readonly IGameRepository _gameRepository;
    private readonly IConfigRepository _configRepository;
    private readonly GameEngine _gameEngine;
    
    public List<string> ConfigurationNames { get; set; } = [];
    public string Username { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public CreateSaveGame(IGameRepository gameRepository, IConfigRepository configRepository, GameEngine gameEngine)
    {
        _gameRepository = gameRepository;
        _configRepository = configRepository;
        _gameEngine = gameEngine;
    }
    
    public IActionResult OnGet(string message)
    {
        Username = HttpContext.Session.GetString("Username")!;
        Message = message;
        ConfigurationNames = _configRepository.GetConfigurationNames();
        return Page();
    }

    
    [BindProperty]
    public string GameModeInput { get; set; } = string.Empty;
    [BindProperty]
    public string PlayerA { get; set; } = string.Empty;
    [BindProperty]
    public string PlayerB { get; set; } = string.Empty;
    [BindProperty]
    public string Configuration { get; set; } = string.Empty;
    [BindProperty]
    public string PlayerXDifficultyInput { get; set; } = string.Empty;
    [BindProperty]
    public string PlayerODifficultyInput { get; set; } = string.Empty;
    public IActionResult OnPostCreate()
    {
        EGameMode gameMode = (EGameMode)int.Parse(GameModeInput);
        if (!TryParseDifficulty(PlayerXDifficultyInput, out var playerXDifficulty) ||
            !TryParseDifficulty(PlayerODifficultyInput, out var playerODifficulty))
        {
            return RedirectToPage("CreateSaveGame", new { message = "Invalid difficulty" });
        }
        var chosenConfig = _configRepository.GetConfigurationByName(Configuration);
        var gameState = _gameEngine.CreateInitialState(chosenConfig);
        gameState.PlayerXDifficulty = gameMode == EGameMode.AiVsAi ? playerXDifficulty : null;
        gameState.PlayerODifficulty = gameMode is EGameMode.PlayerVsAi or EGameMode.AiVsAi
            ? playerODifficulty
            : null;
        var saveGameName = _gameRepository.GenerateSaveGameName(PlayerA, PlayerB, gameMode, Configuration);
        _gameRepository.SaveGame(saveGameName, gameState.ToJsonString(), Configuration, PlayerA, PlayerB, gameMode);
        
        HttpContext.Session.SetString("SaveGameName", saveGameName);
        return RedirectToPage("GameBoard", new { message = "Game created successfully" });
    }

    private static bool TryParseDifficulty(string input, out EAiDifficulty difficulty) =>
        Enum.TryParse(input, out difficulty) && Enum.IsDefined(difficulty);
}