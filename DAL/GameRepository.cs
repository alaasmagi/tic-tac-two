using Base.Contracts.DTO;
using Base.DataAccess.EF;
using Base.DTO;
using Contracts.DataAccess;
using Domain;
using DTO.DataAccess;
using DTO.DataAccess.Mappers;
using Microsoft.EntityFrameworkCore;

namespace DAL;

public class GameRepository(AppDbContext repositoryDbContext, GameEntityMapper repositoryMapper)
    : BaseRepository<Game, GameEntity, GameEntityMapper>(repositoryDbContext, repositoryMapper),
        IGameRepository
{
    public async Task<IMethodResponse<IEnumerable<Game>>> GetAllForUserAsync(Guid userId)
    {
        // CreatedBy holds the creating user's id as text (Base metadata).
        var creator = userId.ToString();
        var entities = await GetQuery()
            .Where(g => g.PlayerXUserId == userId || g.PlayerOUserId == userId || g.CreatedBy == creator)
            .OrderByDescending(g => g.UpdatedAt)
            .ToListAsync();

        return MethodResponse<IEnumerable<Game>>.Success(RepositoryMapper.Map(entities)!);
    }
}
