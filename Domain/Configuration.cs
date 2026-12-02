using Base.Domain;
using GameBrain;

namespace Domain;

public class Configuration : BaseEntityWithConcurrency
{
    public const int MinBoardSize = 3;
    public const int MaxBoardSize = 25;
    public const int MaxNameLength = 128;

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

    public bool IsVisibleTo(Guid userId) => IsBuiltIn || OwnerUserId == userId;

    // Returns the first broken rule, or null when the settings describe a playable game.
    public string? Validate()
    {
        if (string.IsNullOrWhiteSpace(Name) || Name.Length > MaxNameLength)
        {
            return $"Name is required and at most {MaxNameLength} characters";
        }

        if (BoardWidth is < MinBoardSize or > MaxBoardSize || BoardHeight is < MinBoardSize or > MaxBoardSize)
        {
            return $"Board width and height must be between {MinBoardSize} and {MaxBoardSize}";
        }

        if (GridSizeAndWinCondition < MinBoardSize || GridSizeAndWinCondition > Math.Min(BoardWidth, BoardHeight))
        {
            return $"Grid size must be between {MinBoardSize} and the smaller board side";
        }

        if (GridStartPosX < 0 || GridStartPosX > BoardWidth - GridSizeAndWinCondition ||
            GridStartPosY < 0 || GridStartPosY > BoardHeight - GridSizeAndWinCondition)
        {
            return "The grid must fit on the board at its start position";
        }

        if (GamePiecesPerPlayer < GridSizeAndWinCondition)
        {
            return "Each player needs at least as many pieces as the win condition";
        }

        if (RelocatePiecesAfterMoves < 0)
        {
            return "The unlock threshold cannot be negative";
        }

        return null;
    }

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
