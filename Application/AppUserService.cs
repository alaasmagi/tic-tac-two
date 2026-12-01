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
    // Every authenticated request syncs the user; LastSeenAt is only written this often to avoid a write per request.
    private static readonly TimeSpan LastSeenRefreshInterval = TimeSpan.FromMinutes(5);

    public async Task<IMethodResponse<AppUser>> SyncFromTokenAsync(Guid userId, string displayName)
    {
        var now = DateTime.UtcNow;
        var existing = await ServiceRepository.GetByIdAsync(userId);
        if (!existing.Successful)
        {
            var created = await ServiceRepository.CreateAsync(new AppUser
            {
                Id = userId,
                DisplayName = displayName,
                LastSeenAt = now
            });
            if (!created.Successful)
            {
                return created;
            }

            // Two first requests of the same user can race; the loser's insert fails and the user already exists.
            var saved = await ServiceUow.TrySaveChangesAsync();
            return saved.Successful ? created : await ServiceRepository.GetByIdAsync(userId);
        }

        var user = existing.Value!;
        if (user.DisplayName == displayName && now - user.LastSeenAt < LastSeenRefreshInterval)
        {
            return existing;
        }

        user.DisplayName = displayName;
        user.LastSeenAt = now;
        return await UpdateAsync(user.Id, user);
    }
}
