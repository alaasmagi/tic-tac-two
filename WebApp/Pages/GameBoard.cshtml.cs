using System.Drawing;
using Contracts.Application;
using DTO.Web;
using DTO.Web.Mappers;
using GameBrain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace WebApp.Pages;

public class GameBoard : PageModel
{ 
    private readonly IGameService _gameService;
    private readonly IAppUserService _appUserService;
    private readonly GameEngine _gameEngine;
    private readonly AiBrain _aiBrain;
    private readonly GameDtoMapper _gameMapper;
    
    public string Username { get; set; } = string.Empty;
    public string PlayerALabel { get; set; } = string.Empty;
    public string PlayerBLabel { get; set; } = string.Empty;
    public GameDto Game { get; set; } = default!;
    public GameState CurrentState => Game.State;
    public bool IsCurrentUsersTurn { get; set; }
    public bool IsMovingGridOrPiecesUnlocked { get; set; }
    public string Message { get; set; } = string.Empty;
    
    public GameBoard(IGameService gameService, IAppUserService appUserService, GameEngine gameEngine,
        AiBrain aiBrain, GameDtoMapper gameMapper)
    {
        _gameService = gameService;
        _appUserService = appUserService;
        _gameEngine = gameEngine;
        _aiBrain = aiBrain;
        _gameMapper = gameMapper;
    }
    
    public async Task<IActionResult> OnGetAsync(string message)
    {
        Message = message;
        Username = CurrentUser.GetUsername(HttpContext.Session);
        var userId = CurrentUser.GetUserId(HttpContext.Session);
        if (userId == null || !await LoadGameAsync())
        {
            return RedirectToPage("ShowGames");
        }

        PlayerALabel = await PlayerLabelAsync(Game.PlayerXUserId, Game.PlayerXDifficulty);
        PlayerBLabel = await PlayerLabelAsync(Game.PlayerOUserId, Game.PlayerODifficulty);
        IsMovingGridOrPiecesUnlocked = _gameEngine.GetAllowedActions(CurrentState).TurnsUntilUnlock == 0;

        if (!IsGameFinished(CurrentState))
        {
            await CheckForAiMoveAsync();
        }

        IsCurrentUsersTurn = (CurrentState.NextMoveBy == EGamePiece.X ? Game.PlayerXUserId : Game.PlayerOUserId) == userId;
        return Page();
    }
    
    [BindProperty]
    public string GameButton { get; set; } = string.Empty;
    public async Task<IActionResult> OnPostSelectAsync()
    { 
        if (!await LoadGameAsync())
        {
            return RedirectToPage("ShowGames");
        }

        var state = CurrentState;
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
        
        var saveError = await SaveStateAsync(result.State);
        return RedirectToPage("GameBoard", new { message = saveError ?? string.Empty });
    }

    public async Task CheckForAiMoveAsync()
    {
        if (CurrentState.GetDifficulty(CurrentState.NextMoveBy) != null)
        {
            var saveError = await SaveStateAsync(_aiBrain.AiMove(CurrentState));
            if (saveError != null)
            {
                Message = saveError;
            }
        } 
    }

    [BindProperty]
    public Guid DeleteGameId { get; set; }
    [BindProperty]
    public string DeleteGameToken { get; set; } = string.Empty;
    public async Task<IActionResult> OnPostDeleteAsync()
    {
        await _gameService.RemoveAsync(DeleteGameId, DeleteGameToken);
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

    private async Task<bool> LoadGameAsync()
    {
        if (!Guid.TryParse(HttpContext.Session.GetString("GameId"), out var gameId))
        {
            return false;
        }

        var game = await _gameService.GetByIdAsync(gameId);
        if (!game.Successful)
        {
            return false;
        }

        Game = _gameMapper.Map(game.Value)!;
        return true;
    }

    // Returns an error message when the save fails, e.g. because someone else saved the game first.
    private async Task<string?> SaveStateAsync(GameState newState)
    {
        var saved = await _gameService.UpdateAsync(Game.Id, _gameMapper.Map(Game with { State = newState })!,
            Game.ConcurrencyToken);
        if (!saved.Successful)
        {
            return saved.Error!.Message;
        }

        Game = _gameMapper.Map(saved.Value)!;
        return null;
    }

    private async Task<string> PlayerLabelAsync(Guid? userId, EAiDifficulty? difficulty)
    {
        if (difficulty != null)
        {
            return $"Computer · {difficulty}";
        }

        if (userId == null)
        {
            return "Guest";
        }

        var user = await _appUserService.GetByIdAsync(userId.Value);
        return user.Successful ? user.Value!.DisplayName : "Guest";
    }

    public bool IsGameFinished(GameState gameState)
    {
        return _gameEngine.GetStatus(gameState) != EGameStatus.UnFinished;
    }
}
