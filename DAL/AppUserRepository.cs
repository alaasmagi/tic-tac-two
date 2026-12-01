using Base.DataAccess.EF;
using Contracts.DataAccess;
using Domain;
using DTO.DataAccess;
using DTO.DataAccess.Mappers;

namespace DAL;

public class AppUserRepository(AppDbContext repositoryDbContext, AppUserEntityMapper repositoryMapper)
    : BaseRepository<AppUser, AppUserEntity, AppUserEntityMapper>(repositoryDbContext, repositoryMapper),
        IAppUserRepository;
