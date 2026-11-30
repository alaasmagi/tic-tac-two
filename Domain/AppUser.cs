using Base.Domain;

namespace Domain;

public class AppUser : BaseEntityWithMeta
{
    public string DisplayName { get; set; } = default!;
    public DateTime LastSeenAt { get; set; }
}
