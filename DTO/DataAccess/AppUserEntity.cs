using System.ComponentModel.DataAnnotations;
using Base.Domain;

namespace DTO.DataAccess;

public class AppUserEntity : BaseEntityWithMeta
{
    [Required]
    [MaxLength(128)]
    public string DisplayName { get; set; } = default!;

    public DateTime LastSeenAt { get; set; }
}
