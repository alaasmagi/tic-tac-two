using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Base.Domain;
using GameBrain;

namespace DTO.DataAccess;

public class GameEntity : BaseEntityWithMetaConcurrency
{
    [Required]
    [MaxLength(256)]
    public string Name { get; set; } = default!;

    public Guid ConfigurationId { get; set; }
    public Guid? PlayerXUserId { get; set; }
    public Guid? PlayerOUserId { get; set; }
    public EAiDifficulty? PlayerXDifficulty { get; set; }
    public EAiDifficulty? PlayerODifficulty { get; set; }

    [Required]
    [Column(TypeName = "jsonb")]
    public string State { get; set; } = default!;

    public EGameStatus Status { get; set; }
}
