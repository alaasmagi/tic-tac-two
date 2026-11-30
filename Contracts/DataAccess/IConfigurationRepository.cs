using Base.Contracts.DataAccess;
using Base.Contracts.DTO;
using Domain;

namespace Contracts.DataAccess;

/// <summary>Configurations; "visible" means built-in (no owner) or owned by the given user.</summary>
public interface IConfigurationRepository : IBaseRepository<Configuration>
{
    Task<IMethodResponse<IEnumerable<Configuration>>> GetAllVisibleAsync(Guid userId);
}
