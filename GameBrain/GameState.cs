using System.Drawing;

namespace GameBrain;

public class GameState
{ 
    public int Id { get; set; }
    public EGamePiece [][] GameBoard { get; set; }
    public EGamePiece NextMoveBy { get; set; } = EGamePiece.O;
    public EGameGrid [][] GameGrid { get; set; }
    public EGameStatus CurrentStatus { get; set; }
    public GameConfig GameConfiguration { get; set; }
    public int XPiecesCount { get; set; }
    public int OPiecesCount { get; set; }

    public List<Point> AiPlacedXPieces { get; set; } = new();
    public List<Point> AiPlacedOPieces { get; set; } = new();

    // null means a human player, a value means a computer player.
    public EAiDifficulty? PlayerXDifficulty { get; set; }
    public EAiDifficulty? PlayerODifficulty { get; set; }

    public GameState(EGamePiece[][] gameBoard, EGameGrid[][] gameGrid, GameConfig gameConfiguration, EGameStatus currentStatus)
    {
        GameBoard = gameBoard;
        GameGrid = gameGrid;
        GameConfiguration = gameConfiguration;
        CurrentStatus = currentStatus;
    }

    public string ToJsonString()
    {
        return System.Text.Json.JsonSerializer.Serialize(this);
    }

    public EAiDifficulty? GetDifficulty(EGamePiece player) =>
        player == EGamePiece.X ? PlayerXDifficulty : PlayerODifficulty;

    // Saves made before difficulties existed store none, so their computer players play Easy.
    public void SetMissingDifficulties(EGameMode gameMode)
    {
        if (gameMode == EGameMode.AiVsAi)
        {
            PlayerXDifficulty ??= EAiDifficulty.Easy;
        }

        if (gameMode is EGameMode.PlayerVsAi or EGameMode.AiVsAi)
        {
            PlayerODifficulty ??= EAiDifficulty.Easy;
        }
    }

    public GameState Clone()
    {
        var copy = (GameState)MemberwiseClone();
        copy.GameBoard = GameBoard.Select(column => (EGamePiece[])column.Clone()).ToArray();
        copy.GameGrid = GameGrid.Select(column => (EGameGrid[])column.Clone()).ToArray();
        copy.GameConfiguration = GameConfiguration.Clone();
        copy.AiPlacedXPieces = new List<Point>(AiPlacedXPieces);
        copy.AiPlacedOPieces = new List<Point>(AiPlacedOPieces);
        return copy;
    }
}
