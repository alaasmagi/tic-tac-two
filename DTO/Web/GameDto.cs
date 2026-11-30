using GameBrain;

namespace DTO.Web;

public record GameDto(
    Guid Id,
    string Name,
    Guid ConfigurationId,
    Guid? PlayerXUserId,
    Guid? PlayerOUserId,
    EAiDifficulty? PlayerXDifficulty,
    EAiDifficulty? PlayerODifficulty,
    EGameStatus Status,
    GameState State,
    string ConcurrencyToken,
    DateTime UpdatedAt);
