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

    // The mode is not stored: computer players are the ones with a difficulty.
    public EGameMode Mode => PlayerXDifficulty != null
        ? EGameMode.AiVsAi
        : PlayerODifficulty != null ? EGameMode.PlayerVsAi : EGameMode.PlayerVsPlayer;

    // Computer-only games have no player users, so their creator counts as a participant.
    public bool IsParticipant(Guid userId) =>
        PlayerXUserId == userId || PlayerOUserId == userId || CreatedBy == userId.ToString();

    public EGamePiece PieceOf(Guid userId) => PlayerXUserId == userId
        ? EGamePiece.X
        : PlayerOUserId == userId ? EGamePiece.O : EGamePiece.Empty;

    public bool CanBeJoinedBy(Guid userId) =>
        Mode == EGameMode.PlayerVsPlayer && PlayerOUserId == null && PlayerXUserId != userId;
}
