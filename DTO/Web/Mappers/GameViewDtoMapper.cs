using Base.Contracts.DTO;
using Domain;
using GameBrain;

namespace DTO.Web.Mappers;

/// <summary>Maps what a user sees of a game to the API response. Response-only: there is no way back to a snapshot.</summary>
public class GameViewDtoMapper(MoveDtoMapper moveMapper) : IMapper<GameViewDto, GameSnapshot>
{
    public GameViewDto? Map(GameSnapshot? entity)
    {
        if (entity == null)
        {
            return null;
        }

        var game = entity.Game;
        var configuration = entity.Configuration;
        var allowed = entity.AllowedActions;
        var isMyTurn = entity.IsViewerTurn;

        return new GameViewDto(
            game.Id,
            game.Name,
            new ConfigurationSummaryDto(configuration.Id, configuration.Name, configuration.BoardWidth,
                configuration.BoardHeight, configuration.GridSizeAndWinCondition, configuration.GamePiecesPerPlayer,
                configuration.RelocatePiecesAfterMoves),
            [
                Player(EGamePiece.X, game.PlayerXUserId, entity.PlayerX, game.PlayerXDifficulty, entity),
                Player(EGamePiece.O, game.PlayerOUserId, entity.PlayerO, game.PlayerODifficulty, entity)
            ],
            game.State.GameBoard.Select(column => column.ToArray()).ToArray(),
            new GridDto(entity.GridPosition.X, entity.GridPosition.Y, configuration.GridSizeAndWinCondition),
            game.Status,
            game.ConcurrencyToken,
            new AllowedActionsDto(isMyTurn, entity.ViewerPiecesLeft, isMyTurn && allowed.CanMoveGrid,
                isMyTurn && allowed.CanRelocate, allowed.TurnsUntilUnlock),
            moveMapper.Map(entity.AppliedMoves)!.ToList());
    }

    public GameSnapshot? Map(GameViewDto? entity) =>
        throw new NotSupportedException("GameViewDto is a response and is never mapped back to a snapshot.");

    public IEnumerable<GameViewDto>? Map(IEnumerable<GameSnapshot>? entities) => entities?.Select(e => Map(e)!);

    public IEnumerable<GameSnapshot>? Map(IEnumerable<GameViewDto>? entities) =>
        throw new NotSupportedException("GameViewDto is a response and is never mapped back to a snapshot.");

    private static PlayerDto Player(EGamePiece piece, Guid? userId, AppUser? user, EAiDifficulty? difficulty,
        GameSnapshot snapshot)
    {
        var displayName = difficulty != null ? $"Computer · {difficulty}" : user?.DisplayName ?? "Guest";
        return new PlayerDto(piece, userId, displayName, difficulty, userId != null && userId == snapshot.ViewerUserId);
    }
}
