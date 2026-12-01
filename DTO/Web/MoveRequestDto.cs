namespace DTO.Web;

/// <summary>A move request: the move fields as in <see cref="MoveDto"/> plus the game version the client last saw.</summary>
public record MoveRequestDto(
    string Type,
    int? X,
    int? Y,
    int? FromX,
    int? FromY,
    int? ToX,
    int? ToY,
    string ExpectedVersion);
