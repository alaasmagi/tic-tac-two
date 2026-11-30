using Base.Domain;
using GameBrain;

namespace Domain;

/// <summary>Game settings. Built-in configurations have no owner and are visible to everyone.</summary>
public class Configuration : BaseEntity
{
    public string Name { get; set; } = default!;
    public Guid? OwnerUserId { get; set; }
    public int BoardWidth { get; set; }
    public int BoardHeight { get; set; }
    public int GridSizeAndWinCondition { get; set; }
    public int GridStartPosX { get; set; }
    public int GridStartPosY { get; set; }
    public int GamePiecesPerPlayer { get; set; }
    public int RelocatePiecesAfterMoves { get; set; }

    public bool IsBuiltIn => OwnerUserId == null;

    public GameConfig ToGameConfig() => new()
    {
        Name = Name,
        BoardWidth = BoardWidth,
        BoardHeight = BoardHeight,
        GridSizeAndWinCondition = GridSizeAndWinCondition,
        GridStartPosX = GridStartPosX,
        GridStartPosY = GridStartPosY,
        GamePiecesPerPlayer = GamePiecesPerPlayer,
        RelocatePiecesAfterMoves = RelocatePiecesAfterMoves
    };
}
