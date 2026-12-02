using Base.Authorization;
using Base.Contracts.Authorization;
using Contracts.Application;
using DTO.Web;
using DTO.Web.Mappers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace WebApp.Pages;

[RequirePermission("games", Actions.View)]
public class ShowGames : PageModel
{
    private readonly IGameService _gameService;
    private readonly GameDtoMapper _gameMapper;
    private readonly ICurrentUser _currentUser;
    
    public string Username { get; set; } = string.Empty;
    public List<GameDto> Games { get; set; } = new List<GameDto>();
    public string Message { get; set; } = string.Empty;
    
    public ShowGames(IGameService gameService, GameDtoMapper gameMapper, ICurrentUser currentUser)
    {
        _currentUser = currentUser;
        _gameService = gameService;
        _gameMapper = gameMapper;
    }
    
    public async Task<IActionResult> OnGetAsync(string message)
    {
        var userId = _currentUser.Id;
        Username = _currentUser.Name ?? string.Empty;
        Message = message;

        var games = await _gameService.GetAllForUserAsync(userId);
        Games = games.Successful ? _gameMapper.Map(games.Value)!.ToList() : [];
        return Page();
    }

    [BindProperty]
    public Guid DeleteGameId { get; set; }
    [BindProperty]
    public string DeleteGameToken { get; set; } = string.Empty;
    public async Task<IActionResult> OnPostDeleteAsync()
    {
        var removed = await _gameService.RemoveForParticipantAsync(DeleteGameId, _currentUser.Id, DeleteGameToken);
        return await OnGetAsync(removed.Successful ? "Save game deleted successfully" : removed.Error!.Message);
    }

    [BindProperty]
    public Guid SelectedGameId { get; set; }
    public IActionResult OnPostSelect()
    {
        HttpContext.Session.SetString("GameId", SelectedGameId.ToString());
        return RedirectToPage("GameBoard", new { message = "Save game loaded successfully" });
    }
}
