using Domain;

namespace ConsoleApp;

/// <summary>A console game in progress: the current engine state and who is playing it.</summary>
public class GameSession(GameState state, EGameMode gameMode, string playerAName, string playerBName, string saveGameName)
{
    public GameState State { get; set; } = state;
    public EGameMode GameMode { get; } = gameMode;
    public string PlayerAName { get; } = playerAName;
    public string PlayerBName { get; } = playerBName;
    public string SaveGameName { get; } = saveGameName;
}
