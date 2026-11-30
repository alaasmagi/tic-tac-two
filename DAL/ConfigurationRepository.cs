using Base.Contracts.DTO;
using Base.DataAccess.EF;
using Base.DTO;
using Contracts.DataAccess;
using Domain;
using DTO.DataAccess;
using DTO.DataAccess.Mappers;
using Microsoft.EntityFrameworkCore;

namespace DAL;

public class ConfigurationRepository(AppDbContext repositoryDbContext, ConfigurationEntityMapper repositoryMapper)
    : BaseRepository<Configuration, ConfigurationEntity, ConfigurationEntityMapper>(repositoryDbContext, repositoryMapper),
        IConfigurationRepository
{
    public async Task<IMethodResponse<IEnumerable<Configuration>>> GetAllVisibleAsync(Guid userId)
    {
        var entities = await GetQuery()
            .Where(c => c.OwnerUserId == null || c.OwnerUserId == userId)
            .OrderBy(c => c.Name)
            .ToListAsync();

        return MethodResponse<IEnumerable<Configuration>>.Success(RepositoryMapper.Map(entities)!);
    }
}
