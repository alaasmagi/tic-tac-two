using Domain;

namespace GameBrain;

/// <summary>What the player whose turn it is may do right now. TurnsUntilUnlock is 0 once grid moves and relocation are unlocked.</summary>
public record AllowedActions(
    EGameStatus Status,
    EGamePiece NextMoveBy,
    int XPiecesLeft,
    int OPiecesLeft,
    bool CanPlace,
    bool CanMoveGrid,
    bool CanRelocate,
    int TurnsUntilUnlock);
