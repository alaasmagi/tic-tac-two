namespace GameBrain;

/// <summary>One player action. The private constructor keeps the set of move kinds closed.</summary>
public abstract record GameMove
{
    private GameMove()
    {
    }

    public record Place(int X, int Y) : GameMove;

    /// <summary>Moves the grid so that its top-left corner is at (X, Y).</summary>
    public record MoveGrid(int X, int Y) : GameMove;

    public record Relocate(int FromX, int FromY, int ToX, int ToY) : GameMove;
}
