using Base.Authorization;
using Base.Contracts.Authorization;
using Base.DTO;
using Contracts.Application;
using DTO.Web;
using DTO.Web.Mappers;
using GameBrain;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WebApp.Configuration;

namespace WebApp.API.Controllers;

/// <summary>Games of the signed-in user. Each endpoint needs a games.* permission; the service checks participation.</summary>
[ApiController]
[Route("api/v1/games")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
[EnableRateLimiting(ApiConfiguration.RateLimitPolicy)]
public class GamesController(
    IGameService gameService,
    ICurrentUser currentUser,
    GameViewDtoMapper gameMapper,
    CreateGameRequestDtoMapper createMapper,
    MoveRequestDtoMapper moveMapper) : ControllerBase
{
    private const string Module = "games";

    [HttpGet]
    [RequirePermission(Module, Actions.View)]
    public async Task<ActionResult<IEnumerable<GameViewDto>>> GetMine([FromQuery] EGameStatus? status)
    {
        var games = await gameService.GetSnapshotsForUserAsync(currentUser.Id, status);
        return games.Successful ? gameMapper.Map(games.Value)!.ToList() : this.FromError(games.Error!);
    }

    [HttpGet("{id:guid}")]
    [RequirePermission(Module, Actions.View)]
    public async Task<ActionResult<GameViewDto>> Get(Guid id)
    {
        var game = await gameService.GetSnapshotAsync(id, currentUser.Id,
            currentUser.HasPermission(Module, Actions.ViewAll));
        return game.Successful ? gameMapper.Map(game.Value)! : this.FromError(game.Error!);
    }

    [HttpPost]
    [RequirePermission(Module, Actions.Create)]
    public async Task<ActionResult<GameViewDto>> Create(CreateGameRequestDto request)
    {
        var game = await gameService.StartAsync(createMapper.Map(request)!, currentUser.Id);
        return game.Successful
            ? CreatedAtAction(nameof(Get), new { id = game.Value!.Game.Id }, gameMapper.Map(game.Value))
            : this.FromError(game.Error!);
    }

    [HttpPost("{id:guid}/join")]
    [RequirePermission(Module, GameActions.Play)]
    public async Task<ActionResult<GameViewDto>> Join(Guid id)
    {
        var game = await gameService.JoinAsync(id, currentUser.Id);
        return game.Successful ? gameMapper.Map(game.Value)! : this.FromError(game.Error!);
    }

    [HttpPost("{id:guid}/moves")]
    [RequirePermission(Module, GameActions.Play)]
    public async Task<ActionResult<GameViewDto>> PlayMove(Guid id, MoveRequestDto request)
    {
        var move = moveMapper.Map(request);
        if (move == null)
        {
            return this.FromError(new Error(ErrorDefaults.Codes.MapFailed,
                "Unknown move type or missing coordinates (place and moveGrid need x, y; relocate needs fromX, fromY, toX, toY)"));
        }

        var game = await gameService.PlayMoveAsync(id, currentUser.Id, move, request.ExpectedVersion);
        return game.Successful ? gameMapper.Map(game.Value)! : this.FromError(game.Error!);
    }

    [HttpPost("{id:guid}/advance")]
    [RequirePermission(Module, GameActions.Play)]
    public async Task<ActionResult<GameViewDto>> Advance(Guid id)
    {
        var game = await gameService.AdvanceAsync(id, currentUser.Id);
        return game.Successful ? gameMapper.Map(game.Value)! : this.FromError(game.Error!);
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission(Module, GameActions.Play)]
    public async Task<IActionResult> Delete(Guid id, [FromHeader(Name = "If-Match")] string? ifMatch)
    {
        var removed = await gameService.RemoveForParticipantAsync(id, currentUser.Id, ProblemResults.Version(ifMatch));
        return removed.Successful ? NoContent() : this.FromError(removed.Error!);
    }
}
