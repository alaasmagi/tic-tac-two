using Base.Domain;
using GameBrain;

namespace Domain;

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
