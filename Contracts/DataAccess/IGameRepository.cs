using Base.Contracts.DataAccess;
using Base.Contracts.DTO;
using Domain;

namespace Contracts.DataAccess;

public interface IGameRepository : IBaseRepository<Game>
{
    Task<IMethodResponse<IEnumerable<Game>>> GetAllForUserAsync(Guid userId);
}
