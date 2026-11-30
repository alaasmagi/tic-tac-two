namespace DTO.Web;

public record ConfigurationDto(
    Guid Id,
    string Name,
    Guid? OwnerUserId,
    int BoardWidth,
    int BoardHeight,
    int GridSizeAndWinCondition,
    int GridStartPosX,
    int GridStartPosY,
    int GamePiecesPerPlayer,
    int RelocatePiecesAfterMoves)
{
    public bool IsBuiltIn => OwnerUserId == null;
}
