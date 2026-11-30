using GameBrain;

namespace ConsoleApp;

public class GameSession(GameState state, EGameMode gameMode, string playerAName, string playerBName)
{
    public GameState State { get; set; } = state;
    public EGameMode GameMode { get; } = gameMode;
    public string PlayerAName { get; } = playerAName;
    public string PlayerBName { get; } = playerBName;
}
