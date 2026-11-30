using Base.Application;
using Base.Contracts.DataAccess;
using Base.Contracts.DTO;
using Contracts.Application;
using Contracts.DataAccess;
using Domain;

namespace Application;

public class AppUserService(IBaseUow serviceUow, IAppUserRepository serviceRepository, IMapper<AppUser, AppUser> serviceMapper)
    : BaseService<AppUser, AppUser, IAppUserRepository>(serviceUow, serviceRepository, serviceMapper), IAppUserService
{
    // TODO(keycloak): remove with the username login; the id will be the Keycloak sub, not a generated Guid.
    public async Task<IMethodResponse<AppUser>> UpsertByDisplayNameAsync(string displayName)
    {
        var existing = await ServiceRepository.GetByDisplayNameAsync(displayName);
        if (existing.Successful)
        {
            var user = existing.Value!;
            user.LastSeenAt = DateTime.UtcNow;
            return await UpdateAsync(user.Id, user);
        }

        return await CreateAsync(new AppUser
        {
            Id = Guid.NewGuid(),
            DisplayName = displayName,
            LastSeenAt = DateTime.UtcNow
        });
    }
}
