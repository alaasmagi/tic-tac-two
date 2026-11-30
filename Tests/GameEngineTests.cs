using System.Drawing;
using Domain;
using GameBrain;

namespace Tests;

/// <summary>Tests for the GameEngine API itself: immutability, legal moves and allowed actions.</summary>
public class GameEngineTests
{
    private readonly GameEngine _engine = new();

    private static GameConfig Config(int startX = 0, int startY = 0, int pieces = 4, int relocateAfter = 4) => new()
    {
        Name = "Test",
        BoardWidth = 5,
        BoardHeight = 5,
        GridSizeAndWinCondition = 3,
        GridStartPosX = startX,
        GridStartPosY = startY,
        GamePiecesPerPlayer = pieces,
        RelocatePiecesAfterMoves = relocateAfter
    };

    private GameState Play(GameState state, params GameMove[] moves)
    {
        foreach (var move in moves)
        {
            var result = _engine.Apply(state, move);
            Assert.True(result.IsSuccess, result.Error);
            state = result.State;
        }

        return state;
    }

    [Fact]
    public void Clone_DeepCopiesBoardGridConfigAndAiLists()
    {
        var state = _engine.CreateInitialState(Config());
        state.AiPlacedXPieces.Add(new Point(1, 1));

        var copy = state.Clone();
        copy.GameBoard[0][0] = EGamePiece.X;
        copy.GameGrid[4][4] = EGameGrid.Grid;
        copy.GameConfiguration.BoardWidth = 99;
        copy.AiPlacedXPieces.Clear();

        Assert.Equal(EGamePiece.Empty, state.GameBoard[0][0]);
        Assert.Equal(EGameGrid.Empty, state.GameGrid[4][4]);
        Assert.Equal(5, state.GameConfiguration.BoardWidth);
        Assert.Single(state.AiPlacedXPieces);
    }

    [Fact]
    public void Apply_DoesNotMutateInputState()
    {
        var state = Play(_engine.CreateInitialState(Config(relocateAfter: 0)), new GameMove.Place(4, 4));
        var json = state.ToJsonString();

        _engine.Apply(state, new GameMove.Place(3, 3));
        _engine.Apply(state, new GameMove.MoveGrid(1, 1));
        _engine.Apply(state, new GameMove.Relocate(4, 4, 3, 3));

        Assert.Equal(json, state.ToJsonString());
    }

    [Fact]
    public void Apply_InvalidMove_ReturnsErrorAndNoState()
    {
        var state = _engine.CreateInitialState(Config());

        var result = _engine.Apply(state, new GameMove.Place(9, 9));

        Assert.False(result.IsSuccess);
        Assert.Null(result.State);
        Assert.False(string.IsNullOrEmpty(result.Error));
    }

    [Fact]
    public void Apply_RelocateOutsideBoard_ReturnsErrorInsteadOfThrowing()
    {
        var state = Play(_engine.CreateInitialState(Config(relocateAfter: 0)), new GameMove.Place(4, 4), new GameMove.Place(4, 3));

        Assert.False(_engine.Apply(state, new GameMove.Relocate(9, 9, 0, 0)).IsSuccess);
        Assert.False(_engine.Apply(state, new GameMove.Relocate(4, 4, 9, 9)).IsSuccess);
    }

    [Fact]
    public void FinishedGame_HasNoLegalMovesAndRejectsMoves()
    {
        var state = Play(_engine.CreateInitialState(Config()),
            new GameMove.Place(0, 0), new GameMove.Place(4, 0),
            new GameMove.Place(1, 0), new GameMove.Place(4, 1),
            new GameMove.Place(2, 0));

        Assert.Equal(EGameStatus.XWins, _engine.GetStatus(state));
        Assert.Empty(_engine.GetLegalMoves(state));
        Assert.False(_engine.Apply(state, new GameMove.Place(3, 3)).IsSuccess);
        var actions = _engine.GetAllowedActions(state);
        Assert.False(actions.CanPlace || actions.CanMoveGrid || actions.CanRelocate);
    }

    [Fact]
    public void NewGame_OnlyPlacementsAreLegal()
    {
        var state = _engine.CreateInitialState(Config());

        var moves = _engine.GetLegalMoves(state);

        Assert.Equal(25, moves.Count);
        Assert.All(moves, m => Assert.IsType<GameMove.Place>(m));
    }

    [Fact]
    public void NewGame_AllowedActions()
    {
        var actions = _engine.GetAllowedActions(_engine.CreateInitialState(Config(relocateAfter: 4)));

        Assert.Equal(new AllowedActions(EGameStatus.UnFinished, EGamePiece.X, 4, 4, true, false, false, 5), actions);
    }

    [Fact]
    public void AllowedActions_CountDownToUnlockAndTrackPiecesLeft()
    {
        var state = Play(_engine.CreateInitialState(Config(relocateAfter: 2)),
            new GameMove.Place(4, 4), new GameMove.Place(4, 3));

        var locked = _engine.GetAllowedActions(state);
        Assert.Equal(1, locked.TurnsUntilUnlock);
        Assert.Equal(3, locked.XPiecesLeft);
        Assert.Equal(3, locked.OPiecesLeft);
        Assert.False(locked.CanMoveGrid);

        var unlocked = _engine.GetAllowedActions(Play(state, new GameMove.Place(3, 4)));
        Assert.Equal(0, unlocked.TurnsUntilUnlock);
        Assert.Equal(EGamePiece.O, unlocked.NextMoveBy);
        Assert.Equal(2, unlocked.XPiecesLeft);
        Assert.True(unlocked.CanMoveGrid);
        Assert.True(unlocked.CanRelocate);
    }

    [Fact]
    public void AllowedActions_CanPlaceIsFalseWhenOutOfPieces()
    {
        var state = Play(_engine.CreateInitialState(Config(startX: 2, startY: 2, pieces: 3, relocateAfter: 10)),
            new GameMove.Place(0, 0), new GameMove.Place(1, 0),
            new GameMove.Place(0, 1), new GameMove.Place(1, 1),
            new GameMove.Place(0, 4), new GameMove.Place(1, 4));

        var actions = _engine.GetAllowedActions(state);

        Assert.False(actions.CanPlace);
        Assert.Equal(0, actions.XPiecesLeft);
    }

    [Fact]
    public void EveryLegalMove_CanBeApplied()
    {
        var state = Play(_engine.CreateInitialState(Config(relocateAfter: 2)),
            new GameMove.Place(4, 4), new GameMove.Place(4, 3), new GameMove.Place(3, 4));

        var moves = _engine.GetLegalMoves(state);

        Assert.Contains(moves, m => m is GameMove.MoveGrid);
        Assert.Contains(moves, m => m is GameMove.Relocate);
        Assert.All(moves, m => Assert.True(_engine.Apply(state, m).IsSuccess, m.ToString()));
    }

    [Fact]
    public void CreateInitialState_GridThatDoesNotFit_LeavesNoGridAndOToMove()
    {
        var state = _engine.CreateInitialState(Config(startX: 3));

        Assert.Equal(EGamePiece.O, state.NextMoveBy);
        Assert.All(state.GameGrid, column => Assert.All(column, cell => Assert.Equal(EGameGrid.Empty, cell)));
    }
}
