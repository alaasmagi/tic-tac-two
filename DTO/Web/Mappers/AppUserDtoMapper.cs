using Base.Contracts.DTO;
using Domain;

namespace DTO.Web.Mappers;

public class AppUserDtoMapper : IMapper<AppUserDto, AppUser>
{
    public AppUserDto? Map(AppUser? entity) => entity == null
        ? null
        : new AppUserDto(entity.Id, entity.DisplayName, entity.LastSeenAt);

    public AppUser? Map(AppUserDto? entity) => entity == null
        ? null
        : new AppUser { Id = entity.Id, DisplayName = entity.DisplayName, LastSeenAt = entity.LastSeenAt };

    public IEnumerable<AppUserDto>? Map(IEnumerable<AppUser>? entities) => entities?.Select(e => Map(e)!);
    public IEnumerable<AppUser>? Map(IEnumerable<AppUserDto>? entities) => entities?.Select(e => Map(e)!);
}
