using Base.Contracts.Application;
using Base.Contracts.DTO;
using Domain;

namespace Contracts.Application;

public interface IConfigurationService : IBaseService<Configuration>
{
    Task<IMethodResponse<IEnumerable<Configuration>>> GetAllVisibleAsync(Guid userId);
    Task<IMethodResponse<bool>> RemoveOwnedAsync(Guid id, Guid userId);
}
