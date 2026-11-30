using Base.Contracts.DataAccess;
using Base.Contracts.DTO;
using Domain;

namespace Contracts.DataAccess;

public interface IConfigurationRepository : IBaseRepository<Configuration>
{
    Task<IMethodResponse<IEnumerable<Configuration>>> GetAllVisibleAsync(Guid userId);
}
