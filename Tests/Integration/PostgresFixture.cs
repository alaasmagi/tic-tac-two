using Application;
using Application.Mappers;
using DAL;
using Domain;
using GameBrain;
using DTO.DataAccess.Mappers;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;

namespace Tests.Integration;

public class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17").Build();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        await using var context = CreateContext();
        await context.Database.MigrateAsync();
    }

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();

    public AppDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(_container.GetConnectionString()).Options);

    // One "request": a fresh DbContext with the services wired the same way WebApp's DI does it.
    public Scope CreateScope() => new(CreateContext());

    public class Scope(AppDbContext context) : IAsyncDisposable
    {
        public AppDbContext Context { get; } = context;

        public AppUserService Users { get; } = new(new AppUow(context),
            new AppUserRepository(context, new AppUserEntityMapper()), new IdentityMapper<AppUser>());

        public ConfigurationService Configurations { get; } = new(new AppUow(context),
            new ConfigurationRepository(context, new ConfigurationEntityMapper()), new IdentityMapper<Configuration>());

        public GameService Games { get; } = new(new AppUow(context),
            new GameRepository(context, new GameEntityMapper()), new IdentityMapper<Game>(),
            new ConfigurationRepository(context, new ConfigurationEntityMapper()),
            new AppUserRepository(context, new AppUserEntityMapper()), new GameEngine(),
            new AiStrategyFactory(new GameEngine()));

        public ValueTask DisposeAsync() => Context.DisposeAsync();
    }
}

[CollectionDefinition(Name)]
public class PostgresCollection : ICollectionFixture<PostgresFixture>
{
    public const string Name = "Postgres";
}
