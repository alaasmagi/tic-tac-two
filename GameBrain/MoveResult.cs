using System.Diagnostics.CodeAnalysis;
using Domain;

namespace GameBrain;

/// <summary>Outcome of GameEngine.Apply: either the new state or a validation error.</summary>
public class MoveResult
{
    public GameState? State { get; }
    public string? Error { get; }

    [MemberNotNullWhen(true, nameof(State))]
    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess => State != null;

    private MoveResult(GameState? state, string? error)
    {
        State = state;
        Error = error;
    }

    public static MoveResult Success(GameState state) => new(state, null);
    public static MoveResult Failure(string error) => new(null, error);
}
