using Base.Contracts.DTO;
using Base.DataAccess.EF;
using Base.DTO;
using Contracts.DataAccess;
using Domain;
using DTO.DataAccess;
using DTO.DataAccess.Mappers;
using Microsoft.EntityFrameworkCore;

namespace DAL;

public class AppUserRepository(AppDbContext repositoryDbContext, AppUserEntityMapper repositoryMapper)
    : BaseRepository<AppUser, AppUserEntity, AppUserEntityMapper>(repositoryDbContext, repositoryMapper),
        IAppUserRepository
{
    public async Task<IMethodResponse<AppUser>> GetByDisplayNameAsync(string displayName)
    {
        var entity = await GetQuery().FirstOrDefaultAsync(u => u.DisplayName == displayName);
        if (entity == null)
        {
            return MethodResponse<AppUser>.Failure(CreateError(NotFoundErrorCode, NotFoundErrorMessage));
        }

        return MethodResponse<AppUser>.Success(RepositoryMapper.Map(entity)!);
    }
}
