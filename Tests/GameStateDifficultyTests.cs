using System.Text.Json;
using GameBrain;

namespace Tests;

public class GameStateDifficultyTests
{
    private const string OldSaveJson =
        """{"Id":0,"GameBoard":[[0,0,0],[0,0,0],[0,0,0]],"NextMoveBy":1,"GameGrid":[[1,1,1],[1,1,1],[1,1,1]],"CurrentStatus":3,"GameConfiguration":{"Id":0,"Name":"Classical","GamePiecesPerPlayer":4,"BoardWidth":3,"BoardHeight":3,"GridSizeAndWinCondition":3,"GridStartPosX":0,"GridStartPosY":0,"RelocatePiecesAfterMoves":4},"XPiecesCount":0,"OPiecesCount":0,"AiPlacedXPieces":[],"AiPlacedOPieces":[]}""";

    [Theory]
    [InlineData(EGameMode.PlayerVsPlayer, null, null)]
    [InlineData(EGameMode.PlayerVsAi, null, EAiDifficulty.Easy)]
    [InlineData(EGameMode.AiVsAi, EAiDifficulty.Easy, EAiDifficulty.Easy)]
    public void OldSave_LoadsAsEasyForComputerPlayersAndNullForHumans(EGameMode gameMode, EAiDifficulty? x,
        EAiDifficulty? o)
    {
        var state = JsonSerializer.Deserialize<GameState>(OldSaveJson)!;

        state.SetMissingDifficulties(gameMode);

        Assert.Equal(x, state.PlayerXDifficulty);
        Assert.Equal(o, state.PlayerODifficulty);
    }

    [Fact]
    public void StoredDifficulty_SurvivesJsonRoundTripAndIsNotOverwritten()
    {
        var state = JsonSerializer.Deserialize<GameState>(OldSaveJson)!;
        state.PlayerODifficulty = EAiDifficulty.Hard;

        var loaded = JsonSerializer.Deserialize<GameState>(state.ToJsonString())!;
        loaded.SetMissingDifficulties(EGameMode.PlayerVsAi);

        Assert.Null(loaded.PlayerXDifficulty);
        Assert.Equal(EAiDifficulty.Hard, loaded.PlayerODifficulty);
        Assert.Equal(EAiDifficulty.Hard, loaded.GetDifficulty(EGamePiece.O));
        Assert.Equal(EAiDifficulty.Hard, loaded.Clone().PlayerODifficulty);
    }
}
