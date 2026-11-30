using Base.Domain;

namespace Domain;

/// <summary>A player account. Id is the Keycloak subject, so callers assign it instead of the database.</summary>
public class AppUser : BaseEntityWithMeta
{
    public string DisplayName { get; set; } = default!;
    public DateTime LastSeenAt { get; set; }
}
