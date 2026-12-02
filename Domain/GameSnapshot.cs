using System.Drawing;
using GameBrain;

namespace Domain;

/// <summary>A game as one user sees it: its players, that user's options and the moves applied in this request.</summary>
public record GameSnapshot(
    Game Game,
    Configuration Configuration,
    AppUser? PlayerX,
    AppUser? PlayerO,
    Guid ViewerUserId,
    AllowedActions AllowedActions,
    Point GridPosition,
    IReadOnlyList<AppliedMove> AppliedMoves)
{
    public EGamePiece ViewerPiece => Game.PieceOf(ViewerUserId);

    public bool IsViewerTurn => ViewerPiece != EGamePiece.Empty &&
                                Game.Status == EGameStatus.UnFinished &&
                                AllowedActions.NextMoveBy == ViewerPiece;

    public int ViewerPiecesLeft => ViewerPiece switch
    {
        EGamePiece.X => AllowedActions.XPiecesLeft,
        EGamePiece.O => AllowedActions.OPiecesLeft,
        _ => 0
    };
}

public record AppliedMove(EGamePiece Piece, GameMove Move);
