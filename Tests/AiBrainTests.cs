using Domain;
using GameBrain;

namespace Tests;

public class AiBrainTests
{
    private readonly GameEngine _engine = new();
    private readonly AiBrain _aiBrain;

    public AiBrainTests()
    {
        _aiBrain = new AiBrain(_engine, new AiStrategyFactory(_engine));
    }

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
    public void AiMove_BeforeUnlock_PlacesOnePieceWithoutMutatingInput()
    {
        var state = _engine.CreateInitialState(Config(relocateAfter: 4));
        state.PlayerXDifficulty = EAiDifficulty.Easy;
        var json = state.ToJsonString();

        var next = _aiBrain.AiMove(state);

        Assert.Equal(json, state.ToJsonString());
        Assert.Equal(1, next.XPiecesCount);
        Assert.Equal(EGamePiece.O, next.NextMoveBy);
    }

    [Fact]
    public void AiMove_ForHumanPlayer_Throws()
    {
        var state = _engine.CreateInitialState(Config(relocateAfter: 4));
        state.SetMissingDifficulties(EGameMode.PlayerVsAi);

        Assert.Throws<InvalidOperationException>(() => _aiBrain.AiMove(state));
    }

    [Fact]
    public void AiVsAi_EveryTurnPassesToTheOtherPlayer()
    {
        for (var game = 0; game < 50; game++)
        {
            var state = _engine.CreateInitialState(Config(relocateAfter: 2));
            state.SetMissingDifficulties(EGameMode.AiVsAi);
            for (var turn = 0; turn < 40 && _engine.GetStatus(state) == EGameStatus.UnFinished; turn++)
            {
                var player = state.NextMoveBy;
                state = _aiBrain.AiMove(state);

                Assert.NotEqual(player, state.NextMoveBy);
            }
        }
    }
}
