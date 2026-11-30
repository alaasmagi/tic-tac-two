using Base.Contracts.DataAccess;
using Base.Contracts.DTO;
using Domain;

namespace Contracts.DataAccess;

public interface IAppUserRepository : IBaseRepository<AppUser>
{
    // TODO(keycloak): only the temporary username login looks users up by name; remove with it.
    Task<IMethodResponse<AppUser>> GetByDisplayNameAsync(string displayName);
}
