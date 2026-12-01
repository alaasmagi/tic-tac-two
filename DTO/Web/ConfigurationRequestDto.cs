namespace DTO.Web;

public record ConfigurationRequestDto(
    string Name,
    int BoardWidth,
    int BoardHeight,
    int GridSizeAndWinCondition,
    int GridStartPosX,
    int GridStartPosY,
    int GamePiecesPerPlayer,
    int RelocatePiecesAfterMoves);
