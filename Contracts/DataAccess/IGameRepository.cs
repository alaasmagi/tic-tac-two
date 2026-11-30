using Base.Contracts.DataAccess;
using Base.Contracts.DTO;
using Domain;

namespace Contracts.DataAccess;

/// <summary>Games; a user's games are the ones they play in or created (computer-only games have no player users).</summary>
public interface IGameRepository : IBaseRepository<Game>
{
    Task<IMethodResponse<IEnumerable<Game>>> GetAllForUserAsync(Guid userId);
}
