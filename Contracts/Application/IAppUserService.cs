using Base.Contracts.Application;
using Base.Contracts.DTO;
using Domain;

namespace Contracts.Application;

public interface IAppUserService : IBaseService<AppUser>
{
    // TODO(keycloak): temporary username login; Keycloak will supply the user id (sub) instead.
    Task<IMethodResponse<AppUser>> UpsertByDisplayNameAsync(string displayName);
}
