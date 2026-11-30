using Base.Contracts.DTO;
using Domain;

namespace DTO.DataAccess.Mappers;

public class AppUserEntityMapper : IMapper<AppUser, AppUserEntity>
{
    public AppUser? Map(AppUserEntity? entity) => entity == null
        ? null
        : new AppUser
        {
            Id = entity.Id,
            DisplayName = entity.DisplayName,
            LastSeenAt = entity.LastSeenAt,
            CreatedAt = entity.CreatedAt,
            CreatedBy = entity.CreatedBy,
            UpdatedAt = entity.UpdatedAt,
            UpdatedBy = entity.UpdatedBy
        };

    public AppUserEntity? Map(AppUser? entity) => entity == null
        ? null
        : new AppUserEntity
        {
            Id = entity.Id,
            DisplayName = entity.DisplayName,
            LastSeenAt = entity.LastSeenAt,
            CreatedAt = entity.CreatedAt,
            CreatedBy = entity.CreatedBy,
            UpdatedAt = entity.UpdatedAt,
            UpdatedBy = entity.UpdatedBy
        };

    public IEnumerable<AppUser>? Map(IEnumerable<AppUserEntity>? entities) => entities?.Select(e => Map(e)!);
    public IEnumerable<AppUserEntity>? Map(IEnumerable<AppUser>? entities) => entities?.Select(e => Map(e)!);
}
