using Base.Domain;
using GameBrain;

namespace Domain;

/// <summary>
/// A game in progress or finished. A null player user id means a computer (difficulty set) or a guest.
/// Difficulties and status are read from State, which the engine and AI use, so they can never disagree.
/// </summary>
public class Game : BaseEntityWithMetaConcurrency
{
    public string Name { get; set; } = default!;
    public Guid ConfigurationId { get; set; }
    public Guid? PlayerXUserId { get; set; }
    public Guid? PlayerOUserId { get; set; }
    public GameState State { get; set; } = default!;

    public EAiDifficulty? PlayerXDifficulty => State.PlayerXDifficulty;
    public EAiDifficulty? PlayerODifficulty => State.PlayerODifficulty;
    public EGameStatus Status => State.CurrentStatus;
}
