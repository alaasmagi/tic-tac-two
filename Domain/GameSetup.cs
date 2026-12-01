using GameBrain;

namespace Domain;

/// <summary>What a user asks for when starting a game. Difficulties apply only to the computer players of the mode.</summary>
public record GameSetup(
    string Name,
    Guid ConfigurationId,
    EGameMode Mode,
    EAiDifficulty? PlayerXDifficulty,
    EAiDifficulty? PlayerODifficulty)
{
    public const int MaxNameLength = 256;

    // Returns the first broken rule, or null when the game can be started.
    public string? Validate()
    {
        if (string.IsNullOrWhiteSpace(Name) || Name.Length > MaxNameLength)
        {
            return $"Name is required and at most {MaxNameLength} characters";
        }

        return Enum.IsDefined(Mode) ? null : "Unknown game mode";
    }
}
