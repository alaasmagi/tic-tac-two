using GameBrain;

namespace DTO.Web;

/// <summary>
/// A game as the calling user sees it. Board[x][y] uses the engine's coordinates (x = column, y = row);
/// Version is the value to send back as expectedVersion / If-Match.
/// </summary>
public record GameViewDto(
    Guid Id,
    string Name,
    ConfigurationSummaryDto Configuration,
    IReadOnlyList<PlayerDto> Players,
    EGamePiece[][] Board,
    GridDto Grid,
    EGameStatus Status,
    string Version,
    AllowedActionsDto AllowedActions,
    IReadOnlyList<MoveDto> AppliedMoves);

public record ConfigurationSummaryDto(
    Guid Id,
    string Name,
    int BoardWidth,
    int BoardHeight,
    int GridSizeAndWinCondition,
    int GamePiecesPerPlayer,
    int RelocatePiecesAfterMoves);

public record PlayerDto(EGamePiece Piece, Guid? UserId, string DisplayName, EAiDifficulty? Difficulty, bool IsMe);

public record GridDto(int X, int Y, int Size);

public record AllowedActionsDto(bool IsMyTurn, int PiecesLeft, bool CanMoveGrid, bool CanRelocate, int TurnsUntilUnlock);
