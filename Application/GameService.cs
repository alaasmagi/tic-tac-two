using Base.Application;
using Base.Contracts.DataAccess;
using Base.Contracts.DTO;
using Contracts.Application;
using Contracts.DataAccess;
using Domain;

namespace Application;

public class GameService(IBaseUow serviceUow, IGameRepository serviceRepository, IMapper<Game, Game> serviceMapper)
    : BaseService<Game, Game, IGameRepository>(serviceUow, serviceRepository, serviceMapper), IGameService
{
    public Task<IMethodResponse<IEnumerable<Game>>> GetAllForUserAsync(Guid userId) =>
        ServiceRepository.GetAllForUserAsync(userId);
}
