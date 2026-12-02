using GameBrain;

namespace DTO.Web;

public record CreateGameRequestDto(
    string Name,
    Guid ConfigurationId,
    EGameMode Mode,
    EAiDifficulty? PlayerXDifficulty,
    EAiDifficulty? PlayerODifficulty);
