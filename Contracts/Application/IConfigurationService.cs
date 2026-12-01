using Base.Contracts.Application;
using Base.Contracts.DTO;
using Domain;

namespace Contracts.Application;

/// <summary>Configurations: built-in ones are visible to everyone, owned ones only to their owner, who alone may change them.</summary>
public interface IConfigurationService : IBaseService<Configuration>
{
    Task<IMethodResponse<IEnumerable<Configuration>>> GetAllVisibleAsync(Guid userId);
    Task<IMethodResponse<Configuration>> GetVisibleAsync(Guid id, Guid userId);
    Task<IMethodResponse<Configuration>> CreateOwnedAsync(Configuration configuration, Guid userId);
    Task<IMethodResponse<Configuration>> UpdateOwnedAsync(Guid id, Configuration configuration, Guid userId,
        string? expectedVersion);
    Task<IMethodResponse<bool>> RemoveOwnedAsync(Guid id, Guid userId, string? expectedVersion);
}
