using Application;
using Application.Mappers;
using Base.Contracts.DataAccess;
using Base.Contracts.DTO;
using Contracts.Application;
using Contracts.DataAccess;
using DAL;
using Domain;
using DTO.DataAccess.Mappers;
using DTO.Web.Mappers;
using GameBrain;
using Microsoft.EntityFrameworkCore;

namespace WebApp.Configuration;

public static class ServiceConfiguration
{
    public static IServiceCollection AddPersistence(this IServiceCollection services)
    {
        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(PostgresConnection.FromEnvironment()));
        services.AddScoped<IBaseUow, AppUow>();

        services.AddScoped<AppUserEntityMapper>();
        services.AddScoped<ConfigurationEntityMapper>();
        services.AddScoped<GameEntityMapper>();

        services.AddScoped<IAppUserRepository, AppUserRepository>();
        services.AddScoped<IConfigurationRepository, ConfigurationRepository>();
        services.AddScoped<IGameRepository, GameRepository>();
        return services;
    }

    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<IMapper<AppUser, AppUser>, IdentityMapper<AppUser>>();
        services.AddScoped<IMapper<Domain.Configuration, Domain.Configuration>, IdentityMapper<Domain.Configuration>>();
        services.AddScoped<IMapper<Game, Game>, IdentityMapper<Game>>();

        services.AddScoped<IAppUserService, AppUserService>();
        services.AddScoped<IConfigurationService, ConfigurationService>();
        services.AddScoped<IGameService, GameService>();

        services.AddSingleton<GameEngine>();
        services.AddSingleton<AiStrategyFactory>();
        return services;
    }

    public static IServiceCollection AddWebMappers(this IServiceCollection services)
    {
        services.AddSingleton<AppUserDtoMapper>();
        services.AddSingleton<ConfigurationDtoMapper>();
        services.AddSingleton<GameDtoMapper>();
        services.AddSingleton<ConfigurationRequestDtoMapper>();
        services.AddSingleton<CreateGameRequestDtoMapper>();
        services.AddSingleton<MoveDtoMapper>();
        services.AddSingleton<GameViewDtoMapper>();
        services.AddSingleton<MoveRequestDtoMapper>();
        return services;
    }
}
