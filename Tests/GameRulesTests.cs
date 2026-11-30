using System.Drawing;
using GameBrain;

namespace Tests;

/// <summary>Characterization tests: they pin down how the game behaves today, including the odd parts.</summary>
public class GameRulesTests
{
    private static GameConfig Config(int width = 5, int height = 5, int grid = 3, int startX = 0, int startY = 0,
        int pieces = 4, int relocateAfter = 4) => new()
    {
        Name = "Test",
        BoardWidth = width,
        BoardHeight = height,
        GridSizeAndWinCondition = grid,
        GridStartPosX = startX,
        GridStartPosY = startY,
        GamePiecesPerPlayer = pieces,
        RelocatePiecesAfterMoves = relocateAfter
    };

    private static void PlaceAll(GameDriver game, params (int X, int Y)[] cells)
    {
        foreach (var (x, y) in cells)
        {
            Assert.True(game.Place(x, y), $"Place({x},{y}) failed");
        }
    }

    [Fact]
    public void NewGame_XMovesFirstAndGridIsAtStartPosition()
    {
        var game = new GameDriver(Config(startX: 1, startY: 2));

        Assert.Equal(EGamePiece.X, game.NextMoveBy);
        Assert.Equal(new Point(1, 2), game.GridPosition);
        Assert.Equal(EGameStatus.UnFinished, game.Status);
        Assert.Equal(0, game.XPieces);
        Assert.Equal(0, game.OPieces);
    }

    [Fact]
    public void Place_PutsPieceOfCurrentPlayerAndPassesTurn()
    {
        var game = new GameDriver(Config());

        Assert.True(game.Place(1, 1));

        Assert.Equal(EGamePiece.X, game.PieceAt(1, 1));
        Assert.Equal(EGamePiece.O, game.NextMoveBy);
        Assert.Equal(1, game.XPieces);
        Assert.Equal(0, game.OPieces);
    }

    [Fact]
    public void Place_OnOccupiedCell_IsRejectedAndTurnStays()
    {
        var game = new GameDriver(Config());
        game.Place(0, 0);

        Assert.False(game.Place(0, 0));

        Assert.Equal(EGamePiece.X, game.PieceAt(0, 0));
        Assert.Equal(EGamePiece.O, game.NextMoveBy);
        Assert.Equal(0, game.OPieces);
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, -1)]
    [InlineData(5, 0)]
    [InlineData(0, 5)]
    public void Place_OutsideBoard_IsRejected(int x, int y)
    {
        var game = new GameDriver(Config());

        Assert.False(game.Place(x, y));
        Assert.Equal(EGamePiece.X, game.NextMoveBy);
    }

    [Fact]
    public void Place_OutsideGrid_IsAllowed()
    {
        var game = new GameDriver(Config());

        Assert.True(game.Place(4, 4));
        Assert.Equal(EGamePiece.X, game.PieceAt(4, 4));
    }

    [Fact]
    public void Place_WhenPlayerIsOutOfPieces_IsRejected()
    {
        var game = new GameDriver(Config(startX: 2, startY: 2, pieces: 3, relocateAfter: 10));
        PlaceAll(game, (0, 0), (1, 0), (0, 1), (1, 1), (0, 4), (1, 4));

        Assert.False(game.Place(4, 0));

        Assert.Equal(EGamePiece.X, game.NextMoveBy);
        Assert.Equal(3, game.XPieces);
        Assert.Equal(EGamePiece.Empty, game.PieceAt(4, 0));
    }

    [Fact]
    public void GridAndRelocation_AreLockedWhilePlacedPiecesEqualThreshold()
    {
        var game = new GameDriver(Config(startX: 2, startY: 2, relocateAfter: 4));
        PlaceAll(game, (0, 0), (1, 0), (0, 1), (1, 1));

        Assert.False(game.MoveGrid(1, 1));
        Assert.False(game.Relocate(0, 0, 0, 4));
        Assert.Equal(EGamePiece.X, game.NextMoveBy);
    }

    [Fact]
    public void GridAndRelocation_UnlockOncePlacedPiecesExceedThreshold()
    {
        var game = new GameDriver(Config(startX: 2, startY: 2, relocateAfter: 4));
        PlaceAll(game, (0, 0), (1, 0), (0, 1), (1, 1), (0, 3));

        Assert.True(game.MoveGrid(1, 1));
        Assert.True(game.Relocate(0, 0, 4, 0));
    }

    [Fact]
    public void ThresholdZero_DoesNotDisableMovingButUnlocksAfterFirstPiece()
    {
        var game = new GameDriver(Config(relocateAfter: 0));

        Assert.False(game.MoveGrid(1, 1));
        game.Place(4, 4);

        Assert.True(game.MoveGrid(1, 1));
    }

    [Fact]
    public void MoveGrid_MovesGridPassesTurnAndKeepsPieceCounts()
    {
        var game = new GameDriver(Config(relocateAfter: 0));
        game.Place(4, 4);

        Assert.True(game.MoveGrid(2, 1));

        Assert.Equal(new Point(2, 1), game.GridPosition);
        Assert.Equal(EGamePiece.X, game.NextMoveBy);
        Assert.Equal(1, game.XPieces);
        Assert.Equal(0, game.OPieces);
    }

    [Theory]
    [InlineData(3, 0)]
    [InlineData(0, 3)]
    [InlineData(-1, 0)]
    [InlineData(0, -1)]
    public void MoveGrid_ThatDoesNotFitOnBoard_IsRejected(int x, int y)
    {
        var game = new GameDriver(Config(relocateAfter: 0));
        game.Place(4, 4);

        Assert.False(game.MoveGrid(x, y));

        Assert.Equal(new Point(0, 0), game.GridPosition);
        Assert.Equal(EGamePiece.O, game.NextMoveBy);
    }

    [Fact]
    public void MoveGrid_ToCurrentPosition_IsAllowedAndPassesTurn()
    {
        var game = new GameDriver(Config(relocateAfter: 0));
        game.Place(4, 4);

        Assert.True(game.MoveGrid(0, 0));

        Assert.Equal(EGamePiece.X, game.NextMoveBy);
    }

    [Fact]
    public void Relocate_MovesOwnPieceAnywhereAndPassesTurn()
    {
        var game = new GameDriver(Config(relocateAfter: 0));
        PlaceAll(game, (4, 4), (4, 3));

        Assert.True(game.Relocate(4, 4, 3, 0));

        Assert.Equal(EGamePiece.Empty, game.PieceAt(4, 4));
        Assert.Equal(EGamePiece.X, game.PieceAt(3, 0));
        Assert.Equal(EGamePiece.O, game.NextMoveBy);
        Assert.Equal(1, game.XPieces);
    }

    [Theory]
    [InlineData(4, 3, 3, 3)] // opponent's piece
    [InlineData(4, 4, 4, 3)] // target occupied
    [InlineData(3, 4, 3, 3)] // source empty
    public void Relocate_InvalidSourceOrTarget_IsRejected(int fromX, int fromY, int toX, int toY)
    {
        var game = new GameDriver(Config(relocateAfter: 0));
        PlaceAll(game, (4, 4), (4, 3));

        Assert.False(game.Relocate(fromX, fromY, toX, toY));

        Assert.Equal(EGamePiece.X, game.NextMoveBy);
    }

    public static TheoryData<EGamePiece, int[]> WinningLines => new()
    {
        { EGamePiece.X, [0, 1, 1, 1, 2, 1] }, // horizontal
        { EGamePiece.X, [2, 0, 2, 1, 2, 2] }, // vertical
        { EGamePiece.X, [0, 0, 1, 1, 2, 2] }, // diagonal
        { EGamePiece.X, [2, 0, 1, 1, 0, 2] }, // anti-diagonal
        { EGamePiece.O, [0, 1, 1, 1, 2, 1] },
        { EGamePiece.O, [2, 0, 2, 1, 2, 2] },
        { EGamePiece.O, [0, 0, 1, 1, 2, 2] },
        { EGamePiece.O, [2, 0, 1, 1, 0, 2] },
    };

    [Theory]
    [MemberData(nameof(WinningLines))]
    public void FullLineInsideGrid_WinsForItsOwner(EGamePiece winner, int[] line)
    {
        var game = new GameDriver(Config());
        if (winner == EGamePiece.O)
        {
            game.Place(4, 0);
        }

        for (var i = 0; i < 3; i++)
        {
            Assert.Equal(EGameStatus.UnFinished, game.Status);
            game.Place(line[2 * i], line[2 * i + 1]);
            if (i < 2)
            {
                game.Place(4, i + 1);
            }
        }

        Assert.Equal(winner == EGamePiece.X ? EGameStatus.XWins : EGameStatus.OWins, game.Status);
    }

    [Fact]
    public void FullLineOutsideGrid_DoesNotWin()
    {
        var game = new GameDriver(Config());
        PlaceAll(game, (3, 0), (4, 0), (3, 1), (4, 1), (3, 2));

        Assert.Equal(EGameStatus.UnFinished, game.Status);
    }

    [Fact]
    public void MovingGridOverLine_WinsForLineOwnerEvenWhenOpponentMovedIt()
    {
        var game = new GameDriver(Config());
        PlaceAll(game, (3, 0), (4, 0), (3, 1), (4, 1), (3, 2));

        Assert.True(game.MoveGrid(1, 0));

        Assert.Equal(EGameStatus.XWins, game.Status);
    }

    [Fact]
    public void Relocate_CompletingLine_Wins()
    {
        var game = new GameDriver(Config());
        PlaceAll(game, (0, 0), (4, 0), (1, 0), (4, 1), (3, 3), (4, 4));

        Assert.True(game.Relocate(3, 3, 2, 0));

        Assert.Equal(EGameStatus.XWins, game.Status);
    }

    [Fact]
    public void GridMoveCreatingRowsForBothPlayers_IsTie()
    {
        var game = new GameDriver(Config(startX: 2, startY: 2));
        PlaceAll(game, (0, 0), (0, 1), (1, 0), (1, 1), (2, 0), (2, 1));
        Assert.Equal(EGameStatus.UnFinished, game.Status);

        Assert.True(game.MoveGrid(0, 0));

        Assert.Equal(EGameStatus.Tie, game.Status);
    }

    [Fact]
    public void GridMoveCreatingColumnsForBothPlayers_IsTie()
    {
        var game = new GameDriver(Config(startX: 2, startY: 2));
        PlaceAll(game, (0, 0), (1, 0), (0, 1), (1, 1), (0, 2), (1, 2));
        Assert.Equal(EGameStatus.UnFinished, game.Status);

        Assert.True(game.MoveGrid(0, 0));

        Assert.Equal(EGameStatus.Tie, game.Status);
    }

    [Fact]
    public void GridMoveCreatingRowsXThenOThenX_IsXWinNotTie()
    {
        var game = new GameDriver(Config(width: 6, height: 6, startX: 3, startY: 3, pieces: 6));
        PlaceAll(game, (0, 0), (0, 1), (1, 0), (1, 1), (2, 0), (2, 1), (0, 2), (0, 5), (1, 2), (1, 5), (2, 2));
        Assert.Equal(EGameStatus.UnFinished, game.Status);

        Assert.True(game.MoveGrid(0, 0));

        Assert.Equal(EGameStatus.XWins, game.Status);
    }

    [Fact]
    public void GridMoveCreatingBothDiagonalsOnEvenGrid_AntiDiagonalOwnerWinsNotTie()
    {
        var game = new GameDriver(Config(width: 8, height: 8, grid: 4, startX: 4, startY: 4));
        PlaceAll(game, (0, 0), (3, 0), (1, 1), (2, 1), (2, 2), (1, 2), (3, 3), (0, 3));
        Assert.Equal(EGameStatus.UnFinished, game.Status);

        Assert.True(game.MoveGrid(0, 0));

        Assert.Equal(EGameStatus.OWins, game.Status);
    }

    [Fact]
    public void ThresholdEqualToAllPieces_LeavesNoPossibleMove()
    {
        var game = new GameDriver(Config(startX: 2, startY: 2, pieces: 3, relocateAfter: 6));
        PlaceAll(game, (0, 0), (1, 0), (0, 1), (1, 1), (0, 4), (1, 4));

        Assert.False(game.Place(4, 0));
        Assert.False(game.MoveGrid(0, 0));
        Assert.False(game.Relocate(0, 0, 4, 0));
        Assert.Equal(EGameStatus.UnFinished, game.Status);
    }

    [Fact]
    public void Reset_ClearsBoardMovesGridToOriginAndGivesTurnToO()
    {
        var game = new GameDriver(Config(startX: 1, startY: 1));
        PlaceAll(game, (0, 0), (4, 4));

        game.Reset();

        Assert.Equal(EGamePiece.Empty, game.PieceAt(0, 0));
        Assert.Equal(EGamePiece.Empty, game.PieceAt(4, 4));
        Assert.Equal(new Point(0, 0), game.GridPosition);
        Assert.Equal(EGamePiece.O, game.NextMoveBy);
        Assert.Equal(0, game.XPieces);
        Assert.Equal(0, game.OPieces);
        Assert.Equal(EGameStatus.UnFinished, game.Status);
    }
}
