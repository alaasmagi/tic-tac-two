using System.Drawing;
using DAL;
using Domain;
using GameBrain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace WebApp.Pages;

public class GameBoard : PageModel
{ 
    private readonly IGameRepository _gameRepository;
    private readonly GameEngine _gameEngine;
    private readonly AiBrain _aiBrain;
    
    public string Username { get; set; } = string.Empty;
    public string PlayerA { get; set; } = string.Empty;
    public string PlayerB { get; set; } = string.Empty;
    public string PlayerALabel { get; set; } = string.Empty;
    public string PlayerBLabel { get; set; } = string.Empty;
    public GameState CurrentState { get; set; } = default!;
    public EGameMode GameMode { get; set; }
    public bool IsMovingGridOrPiecesUnlocked { get; set; }
    public string SaveGameName { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    
    public GameBoard(AppDbContext context, IGameRepository gameRepository, GameEngine gameEngine, AiBrain aiBrain)
    {
        _gameRepository = gameRepository;
        _gameEngine = gameEngine;
        _aiBrain = aiBrain;
    }
    
    public IActionResult OnGet(string message)
    {
        Message = message;
        Username = HttpContext.Session.GetString("Username")!;
        SaveGameName = HttpContext.Session.GetString("SaveGameName")!;
        
        _gameRepository.LoadGame(SaveGameName, out GameState state, out string playerA, out string playerB, out EGameMode gameMode);
        CurrentState = state;
        PlayerA = playerA;
        PlayerB = playerB;
        GameMode = gameMode;
        PlayerALabel = PlayerLabel(PlayerA, CurrentState.PlayerXDifficulty);
        PlayerBLabel = PlayerLabel(PlayerB, CurrentState.PlayerODifficulty);
        IsMovingGridOrPiecesUnlocked = _gameEngine.GetAllowedActions(CurrentState).TurnsUntilUnlock == 0;

        if (!IsGameFinished(CurrentState))
        {
            CheckForAiMove();
        }
        
        return Page();
    }
    
    [BindProperty]
    public string GameButton { get; set; } = string.Empty;
    public IActionResult OnPostSelect()
    { 
        Username = HttpContext.Session.GetString("Username")!;
        SaveGameName = HttpContext.Session.GetString("SaveGameName")!;
        _gameRepository.LoadGame(SaveGameName, out GameState state, out string playerA, out string playerB, out EGameMode gameMode);
        
        Point selectedButton = GetCoordinatesFromString(HttpContext.Session.GetString("ButtonToMove")!);
        Point nextMove = GetCoordinatesFromString(GameButton);
        bool isMovingGrid = !string.IsNullOrEmpty(HttpContext.Session.GetString("MoveGrid"));
        
        if (nextMove == new Point(-1, -1))
        {
            HttpContext.Session.SetString("ButtonToMove", string.Empty);
            return RedirectToPage("GameBoard", new { message = "Forbidden move" });
        }
        
        if (state.GameBoard[nextMove.X][nextMove.Y] ==
            state.NextMoveBy && selectedButton == new Point(-1, -1) && 
            _gameEngine.GetAllowedActions(state).TurnsUntilUnlock == 0 && !isMovingGrid)
        {
            HttpContext.Session.SetString("ButtonToMove", GameButton);
            return RedirectToPage("GameBoard", new { message = "Button selected, now select its new position" });
        }
        
        GameMove move;
        if (isMovingGrid)
        {
            move = new GameMove.MoveGrid(nextMove.X, nextMove.Y);
        }
        else if (nextMove != selectedButton && selectedButton != new Point(-1, -1))
        {
            move = new GameMove.Relocate(selectedButton.X, selectedButton.Y, nextMove.X, nextMove.Y);
        }
        else
        {
            move = new GameMove.Place(nextMove.X, nextMove.Y);
        }
        var result = _gameEngine.Apply(state, move);

        HttpContext.Session.SetString("MoveGrid", string.Empty);
        HttpContext.Session.SetString("ButtonToMove", string.Empty);
        
        if (!result.IsSuccess)
        {
            return RedirectToPage("GameBoard", new { message = "Forbidden move" });
        }
        
        _gameRepository.SaveGame(SaveGameName, result.State.ToJsonString(), 
            result.State.GameConfiguration.Name, playerA, playerB, gameMode);
        return RedirectToPage("GameBoard", new { message = string.Empty });
    }

    public void CheckForAiMove()
    {
        if ((GameMode == EGameMode.PlayerVsAi && CurrentState.NextMoveBy == EGamePiece.O) ||
            GameMode == EGameMode.AiVsAi)
        {
            CurrentState = _aiBrain.AiMove(CurrentState);
            _gameRepository.SaveGame(SaveGameName, CurrentState.ToJsonString(),  CurrentState.GameConfiguration.Name, 
                PlayerA, PlayerB, GameMode);
        } 
    }

    [BindProperty]
    public string DeleteGameName { get; set; } = string.Empty;
    public IActionResult OnPostDelete()
    {
        if (_gameRepository.DoesSaveGameExist(DeleteGameName))
        {
            _gameRepository.DeleteGame(DeleteGameName);
        }
        return RedirectToPage("ShowGames");
    }

    public IActionResult OnPostMoveGrid()
    {
        HttpContext.Session.SetString("MoveGrid", "Yes");
        return RedirectToPage("GameBoard", new { message = "Select a new position for the grid (topmost, leftmost square)" });
    }

    public Point GetCoordinatesFromString(string input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return  new Point(-1, -1);
        }
        
        Point output = new Point();
        var coords = input.Split(',');
        output.X = int.Parse(coords[0]);
        output.Y = int.Parse(coords[1]);
        return output;
    }

    private static string PlayerLabel(string playerName, EAiDifficulty? difficulty) =>
        difficulty == null ? playerName : $"{playerName} · Computer · {difficulty}";

    public bool IsGameFinished(GameState gameState)
    {
        return _gameEngine.GetStatus(gameState) != EGameStatus.UnFinished;
    }
}