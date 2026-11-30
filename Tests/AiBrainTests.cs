using Domain;
using GameBrain;

namespace Tests;

/// <summary>AiBrain is random, so these tests only check properties that hold for every move it picks.</summary>
public class AiBrainTests
{
    private readonly GameEngine _engine = new();

    private static GameConfig Config(int relocateAfter) => new()
    {
        Name = "Test",
        BoardWidth = 5,
        BoardHeight = 5,
        GridSizeAndWinCondition = 3,
        GamePiecesPerPlayer = 4,
        RelocatePiecesAfterMoves = relocateAfter
    };

    [Fact]
    public void AiMove_BeforeUnlock_PlacesOnePieceAndRecordsIt()
    {
        var state = _engine.CreateInitialState(Config(relocateAfter: 4));
        var json = state.ToJsonString();

        var next = AiBrain.AiMove(_engine, state);

        Assert.Equal(json, state.ToJsonString());
        Assert.Equal(1, next.XPiecesCount);
        Assert.Equal(EGamePiece.O, next.NextMoveBy);
        var placed = Assert.Single(next.AiPlacedXPieces);
        Assert.Equal(EGamePiece.X, next.GameBoard[placed.X][placed.Y]);
    }

    [Fact]
    public void AiVsAi_EveryMoveIsLegalAndAiPiecesMatchTheBoard()
    {
        for (var game = 0; game < 50; game++)
        {
            var state = _engine.CreateInitialState(Config(relocateAfter: 2));
            for (var turn = 0; turn < 40 && _engine.GetStatus(state) == EGameStatus.UnFinished; turn++)
            {
                var player = state.NextMoveBy;
                state = AiBrain.AiMove(_engine, state);

                Assert.NotEqual(player, state.NextMoveBy);
                Assert.All(state.AiPlacedXPieces, p => Assert.Equal(EGamePiece.X, state.GameBoard[p.X][p.Y]));
                Assert.All(state.AiPlacedOPieces, p => Assert.Equal(EGamePiece.O, state.GameBoard[p.X][p.Y]));
                Assert.Equal(state.XPiecesCount, state.AiPlacedXPieces.Count);
                Assert.Equal(state.OPiecesCount, state.AiPlacedOPieces.Count);
            }
        }
    }
}
