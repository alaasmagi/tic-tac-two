using Base.Contracts.Application;
using Base.Contracts.DTO;
using Domain;

namespace Contracts.Application;

public interface IGameService : IBaseService<Game>
{
    Task<IMethodResponse<IEnumerable<Game>>> GetAllForUserAsync(Guid userId);
}
