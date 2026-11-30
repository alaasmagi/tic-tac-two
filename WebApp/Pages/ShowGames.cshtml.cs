using Contracts.Application;
using DTO.Web;
using DTO.Web.Mappers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace WebApp.Pages;

public class ShowGames : PageModel
{
    private readonly IGameService _gameService;
    private readonly GameDtoMapper _gameMapper;
    
    public string Username { get; set; } = string.Empty;
    public List<GameDto> Games { get; set; } = new List<GameDto>();
    public string Message { get; set; } = string.Empty;
    
    public ShowGames(IGameService gameService, GameDtoMapper gameMapper)
    {
        _gameService = gameService;
        _gameMapper = gameMapper;
    }
    
    public async Task<IActionResult> OnGetAsync(string message)
    {
        var userId = CurrentUser.GetUserId(HttpContext.Session);
        Username = CurrentUser.GetUsername(HttpContext.Session);
        Message = message;
        if (userId == null)
        {
            return RedirectToPage("Index");
        }

        var games = await _gameService.GetAllForUserAsync(userId.Value);
        Games = games.Successful ? _gameMapper.Map(games.Value)!.ToList() : [];
        return Page();
    }

    [BindProperty]
    public Guid DeleteGameId { get; set; }
    [BindProperty]
    public string DeleteGameToken { get; set; } = string.Empty;
    public async Task<IActionResult> OnPostDeleteAsync()
    {
        var removed = await _gameService.RemoveAsync(DeleteGameId, DeleteGameToken);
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
