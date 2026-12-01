using System.ComponentModel.DataAnnotations;
using Base.Domain;

namespace DTO.DataAccess;

public class ConfigurationEntity : BaseEntityWithConcurrency
{
    [Required]
    [MaxLength(128)]
    public string Name { get; set; } = default!;

    public Guid? OwnerUserId { get; set; }
    public int BoardWidth { get; set; }
    public int BoardHeight { get; set; }
    public int GridSizeAndWinCondition { get; set; }
    public int GridStartPosX { get; set; }
    public int GridStartPosY { get; set; }
    public int GamePiecesPerPlayer { get; set; }
    public int RelocatePiecesAfterMoves { get; set; }
}
