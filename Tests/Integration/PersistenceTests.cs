using Base.DTO;
using DAL;
using Domain;
using GameBrain;
using Microsoft.EntityFrameworkCore;

namespace Tests.Integration;

[Collection(PostgresCollection.Name)]
public class PersistenceTests(PostgresFixture fixture)
{
    private readonly GameEngine _engine = new();

    private static async Task<AppUser> CreateUserAsync(PostgresFixture.Scope scope, string name)
    {
        var created = await scope.Users.CreateAsync(new AppUser
        {
            Id = Guid.NewGuid(),
            DisplayName = $"{name}-{Guid.NewGuid():N}",
            LastSeenAt = DateTime.UtcNow
        });
        Assert.True(created.Successful, created.Error?.Message);
        return created.Value!;
    }

    private async Task<Game> CreateGameAsync(PostgresFixture.Scope scope, Guid? playerX, Guid? playerO, Guid actor,
        Guid? configurationId = null)
    {
        var configuration = await scope.Configurations.GetByIdAsync(configurationId ?? AppDbContext.ClassicalConfigurationId);
        var created = await scope.Games.CreateAsync(new Game
        {
            Name = "Test game",
            ConfigurationId = configuration.Value!.Id,
            PlayerXUserId = playerX,
            PlayerOUserId = playerO,
            State = _engine.CreateInitialState(configuration.Value.ToGameConfig())
        }, actor);
        Assert.True(created.Successful, created.Error?.Message);
        return created.Value!;
    }

    [Fact]
    public async Task CreateAndLoadGame_RoundTripsJsonbStateAndPromotedColumns()
    {
        await using var setup = fixture.CreateScope();
        var player = await CreateUserAsync(setup, "x");
        var state = _engine.CreateInitialState(new GameConfig { Name = "Classical" });
        state = _engine.Apply(state, new GameMove.Place(1, 1)).State!;
        state = _engine.Apply(state, new GameMove.Place(4, 4)).State!;
        state.PlayerODifficulty = EAiDifficulty.Hard;
        var created = await setup.Games.CreateAsync(new Game
        {
            Name = "Round trip",
            ConfigurationId = AppDbContext.ClassicalConfigurationId,
            PlayerXUserId = player.Id,
            State = state
        }, player.Id);

        await using var read = fixture.CreateScope();
        var loaded = await read.Games.GetByIdAsync(created.Value!.Id);

        Assert.True(loaded.Successful, loaded.Error?.Message);
        Assert.Equal(state.ToJsonString(), loaded.Value!.State.ToJsonString());
        Assert.Equal(player.Id, loaded.Value.PlayerXUserId);
        Assert.Null(loaded.Value.PlayerOUserId);
        Assert.Null(loaded.Value.PlayerXDifficulty);
        Assert.Equal(EAiDifficulty.Hard, loaded.Value.PlayerODifficulty);
        Assert.False(string.IsNullOrEmpty(loaded.Value.ConcurrencyToken));

        var row = await read.Context.Games.AsNoTracking().SingleAsync(g => g.Id == created.Value.Id);
        Assert.Equal(EAiDifficulty.Hard, row.PlayerODifficulty);
        Assert.Equal(EGameStatus.UnFinished, row.Status);
        Assert.Equal(player.Id.ToString(), row.CreatedBy);
    }

    [Fact]
    public async Task SavingGame_WritesStatusColumnFromEngineStatus()
    {
        Game game;
        await using (var setup = fixture.CreateScope())
        {
            game = await CreateGameAsync(setup, null, null, Guid.NewGuid());
        }

        await using var scope = fixture.CreateScope();
        var state = game.State;
        foreach (var (x, y) in new[] { (0, 0), (4, 0), (1, 0), (4, 1), (2, 0) })
        {
            state = _engine.Apply(state, new GameMove.Place(x, y)).State!;
        }

        game.State = state;
        var updated = await scope.Games.UpdateAsync(game.Id, game, game.ConcurrencyToken);

        Assert.True(updated.Successful, updated.Error?.Message);
        Assert.Equal(EGameStatus.XWins, _engine.GetStatus(state));
        var row = await scope.Context.Games.AsNoTracking().SingleAsync(g => g.Id == game.Id);
        Assert.Equal(EGameStatus.XWins, row.Status);
    }

    [Fact]
    public async Task StatusColumn_IsIndexed()
    {
        await using var scope = fixture.CreateScope();

        var indexes = await scope.Context.Database
            .SqlQuery<string>($"SELECT indexdef AS \"Value\" FROM pg_indexes WHERE tablename = 'Games'")
            .ToListAsync();

        Assert.Contains(indexes, definition => definition.Contains("(\"Status\")"));
    }

    [Fact]
    public async Task UpdateWithStaleConcurrencyToken_IsRejected()
    {
        Guid gameId;
        await using (var setup = fixture.CreateScope())
        {
            gameId = (await CreateGameAsync(setup, null, null, Guid.NewGuid())).Id;
        }

        await using var first = fixture.CreateScope();
        await using var second = fixture.CreateScope();
        var firstCopy = (await first.Games.GetByIdAsync(gameId)).Value!;
        var secondCopy = (await second.Games.GetByIdAsync(gameId)).Value!;

        firstCopy.State = _engine.Apply(firstCopy.State, new GameMove.Place(0, 0)).State!;
        var firstSave = await first.Games.UpdateAsync(gameId, firstCopy, firstCopy.ConcurrencyToken);
        secondCopy.State = _engine.Apply(secondCopy.State, new GameMove.Place(1, 1)).State!;
        var staleSave = await second.Games.UpdateAsync(gameId, secondCopy, secondCopy.ConcurrencyToken);

        Assert.True(firstSave.Successful, firstSave.Error?.Message);
        Assert.False(staleSave.Successful);
        Assert.Equal(ErrorDefaults.Codes.ConcurrencyConflict, staleSave.Error!.Code);

        await using var read = fixture.CreateScope();
        var stored = (await read.Games.GetByIdAsync(gameId)).Value!;
        Assert.Equal(EGamePiece.X, stored.State.GameBoard[0][0]);
        Assert.Equal(EGamePiece.Empty, stored.State.GameBoard[1][1]);
    }

    [Fact]
    public async Task RemoveWithStaleConcurrencyToken_IsRejectedAndKeepsGame()
    {
        await using var scope = fixture.CreateScope();
        var game = await CreateGameAsync(scope, null, null, Guid.NewGuid());

        var removed = await scope.Games.RemoveAsync(game.Id, "stale-token");

        Assert.False(removed.Successful);
        Assert.Equal(ErrorDefaults.Codes.ConcurrencyConflict, removed.Error!.Code);
        Assert.True((await scope.Games.ExistsAsync(game.Id)).Value);
    }

    [Fact]
    public async Task DeletingAppUser_NullsGamePlayerReferencesAndKeepsGame()
    {
        Guid gameId;
        Guid playerOId;
        await using (var setup = fixture.CreateScope())
        {
            var playerX = await CreateUserAsync(setup, "x");
            var playerO = await CreateUserAsync(setup, "o");
            playerOId = playerO.Id;
            gameId = (await CreateGameAsync(setup, playerX.Id, playerO.Id, playerX.Id)).Id;

            var removed = await setup.Users.RemoveAsync(playerX.Id);
            Assert.True(removed.Successful, removed.Error?.Message);
        }

        await using var read = fixture.CreateScope();
        var game = await read.Games.GetByIdAsync(gameId);

        Assert.True(game.Successful, game.Error?.Message);
        Assert.Null(game.Value!.PlayerXUserId);
        Assert.Equal(playerOId, game.Value.PlayerOUserId);
    }

    [Fact]
    public async Task BuiltInConfigurations_AreVisibleToEveryone()
    {
        await using var scope = fixture.CreateScope();

        var visible = await scope.Configurations.GetAllVisibleAsync(Guid.NewGuid());

        var classical = Assert.Single(visible.Value!, c => c.Id == AppDbContext.ClassicalConfigurationId);
        Assert.True(classical.IsBuiltIn);
        Assert.Equal(("Classical", 5, 5, 3, 4, 4),
            (classical.Name, classical.BoardWidth, classical.BoardHeight, classical.GridSizeAndWinCondition,
                classical.GamePiecesPerPlayer, classical.RelocatePiecesAfterMoves));
    }

    [Fact]
    public async Task OwnedConfiguration_IsVisibleOnlyToItsOwner()
    {
        await using var scope = fixture.CreateScope();
        var owner = await CreateUserAsync(scope, "owner");
        var other = await CreateUserAsync(scope, "other");
        var created = await scope.Configurations.CreateAsync(OwnedConfiguration(owner.Id));

        var ownerSees = await scope.Configurations.GetAllVisibleAsync(owner.Id);
        var otherSees = await scope.Configurations.GetAllVisibleAsync(other.Id);

        Assert.Contains(ownerSees.Value!, c => c.Id == created.Value!.Id);
        Assert.DoesNotContain(otherSees.Value!, c => c.Id == created.Value!.Id);
        Assert.Contains(otherSees.Value!, c => c.Id == AppDbContext.ClassicalConfigurationId);
    }

    [Fact]
    public async Task RemoveOwnedConfiguration_IsHiddenFromOthersForbiddenForBuiltIns_AndReportsUseByGames()
    {
        AppUser owner;
        AppUser other;
        Configuration configuration;
        Game game;
        await using (var setup = fixture.CreateScope())
        {
            owner = await CreateUserAsync(setup, "owner");
            other = await CreateUserAsync(setup, "other");
            configuration = (await setup.Configurations.CreateAsync(OwnedConfiguration(owner.Id))).Value!;
            game = await CreateGameAsync(setup, owner.Id, null, owner.Id, configuration.Id);
        }

        await using var scope = fixture.CreateScope();
        var byOther = await scope.Configurations.RemoveOwnedAsync(configuration.Id, other.Id, configuration.ConcurrencyToken);
        var builtIn = await scope.Configurations.RemoveOwnedAsync(AppDbContext.ClassicalConfigurationId, owner.Id,
            "built-in-classical");
        var whileUsed = await scope.Configurations.RemoveOwnedAsync(configuration.Id, owner.Id,
            configuration.ConcurrencyToken);

        Assert.Equal(ErrorDefaults.Codes.NotFound, byOther.Error!.Code);
        Assert.Equal(ErrorDefaults.Codes.Forbidden, builtIn.Error!.Code);
        Assert.Equal(ErrorDefaults.Codes.SaveFailed, whileUsed.Error!.Code);

        await using var later = fixture.CreateScope();
        await later.Games.RemoveAsync(game.Id, game.ConcurrencyToken);
        var afterGameRemoved = await later.Configurations.RemoveOwnedAsync(configuration.Id, owner.Id,
            configuration.ConcurrencyToken);
        Assert.True(afterGameRemoved.Successful, afterGameRemoved.Error?.Message);
    }

    [Fact]
    public async Task GetAllForUser_ReturnsGamesTheUserPlaysOrCreated()
    {
        await using var scope = fixture.CreateScope();
        var user = await CreateUserAsync(scope, "user");
        var stranger = await CreateUserAsync(scope, "stranger");
        var playing = await CreateGameAsync(scope, null, user.Id, stranger.Id);
        var computerOnly = await CreateGameAsync(scope, null, null, user.Id);
        var notMine = await CreateGameAsync(scope, stranger.Id, null, stranger.Id);

        var games = (await scope.Games.GetAllForUserAsync(user.Id)).Value!.Select(g => g.Id).ToList();

        Assert.Contains(playing.Id, games);
        Assert.Contains(computerOnly.Id, games);
        Assert.DoesNotContain(notMine.Id, games);
    }

    [Fact]
    public async Task SyncFromToken_CreatesWithSubAsIdThenUpdatesNameButNotLastSeenOnEveryRequest()
    {
        var sub = Guid.NewGuid();
        await using var firstRequest = fixture.CreateScope();
        await using var secondRequest = fixture.CreateScope();
        await using var renamedRequest = fixture.CreateScope();

        var first = await firstRequest.Users.SyncFromTokenAsync(sub, "Alice");
        var second = await secondRequest.Users.SyncFromTokenAsync(sub, "Alice");
        var renamed = await renamedRequest.Users.SyncFromTokenAsync(sub, "Alice Smith");

        Assert.True(first.Successful && second.Successful && renamed.Successful);
        Assert.Equal(sub, first.Value!.Id);
        Assert.Equal(first.Value.LastSeenAt, second.Value!.LastSeenAt);
        Assert.Equal("Alice Smith", renamed.Value!.DisplayName);
        Assert.Equal(first.Value.CreatedAt, renamed.Value.CreatedAt);
    }

    private static Configuration OwnedConfiguration(Guid ownerId) => new()
    {
        Name = $"Owned-{Guid.NewGuid():N}",
        OwnerUserId = ownerId,
        BoardWidth = 6,
        BoardHeight = 6,
        GridSizeAndWinCondition = 3,
        GamePiecesPerPlayer = 5,
        RelocatePiecesAfterMoves = 4
    };
}
