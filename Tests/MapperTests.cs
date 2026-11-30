using Application.Mappers;
using Domain;
using DTO.DataAccess;
using DTO.DataAccess.Mappers;
using DTO.Web;
using DTO.Web.Mappers;
using GameBrain;

namespace Tests;

/// <summary>Domain ⇄ persistence and domain ⇄ web mappers, plus the small domain helpers they rely on.</summary>
public class MapperTests
{
    private readonly GameEngine _engine = new();

    private Game NewGame()
    {
        var state = _engine.CreateInitialState(new GameConfig { Name = "Classical" });
        state = _engine.Apply(state, new GameMove.Place(2, 2)).State!;
        state.PlayerODifficulty = EAiDifficulty.Hard;
        return new Game
        {
            Id = Guid.NewGuid(),
            Name = "Game",
            ConfigurationId = Guid.NewGuid(),
            PlayerXUserId = Guid.NewGuid(),
            State = state,
            ConcurrencyToken = "token",
            CreatedBy = "creator",
            UpdatedBy = "updater"
        };
    }

    [Fact]
    public void GameEntityMapper_WritesColumnsFromStateAndRoundTrips()
    {
        var mapper = new GameEntityMapper();
        var game = NewGame();

        var entity = mapper.Map(game)!;
        var back = mapper.Map(entity)!;

        Assert.Equal(EAiDifficulty.Hard, entity.PlayerODifficulty);
        Assert.Null(entity.PlayerXDifficulty);
        Assert.Equal(EGameStatus.UnFinished, entity.Status);
        Assert.Equal(game.State.ToJsonString(), back.State.ToJsonString());
        Assert.Equal((game.Id, game.Name, game.ConfigurationId, game.PlayerXUserId, game.ConcurrencyToken, game.CreatedBy),
            (back.Id, back.Name, back.ConfigurationId, back.PlayerXUserId, back.ConcurrencyToken, back.CreatedBy));
    }

    [Fact]
    public void GameEntityMapper_DifficultyColumnsWinOverJsonCopy()
    {
        var mapper = new GameEntityMapper();
        var entity = mapper.Map(NewGame())!;
        entity.PlayerODifficulty = EAiDifficulty.Easy;

        var game = mapper.Map(entity)!;

        Assert.Equal(EAiDifficulty.Easy, game.PlayerODifficulty);
        Assert.Equal(EAiDifficulty.Easy, game.State.GetDifficulty(EGamePiece.O));
    }

    [Fact]
    public void GameEntityMapper_UnreadableStateIsAMappingFailure()
    {
        Assert.Null(new GameEntityMapper().Map(new GameEntity { Name = "Broken", State = "null" }));
    }

    [Fact]
    public void GameDtoMapper_CopiesDtoDifficultiesIntoStateWithoutMutatingTheDtoState()
    {
        var mapper = new GameDtoMapper();
        var dto = mapper.Map(NewGame())! with { PlayerXDifficulty = EAiDifficulty.Easy };

        var game = mapper.Map(dto)!;

        Assert.Equal(EAiDifficulty.Easy, game.PlayerXDifficulty);
        Assert.Equal(EAiDifficulty.Hard, game.PlayerODifficulty);
        Assert.Null(dto.State.PlayerXDifficulty);
    }

    [Fact]
    public void ConfigurationMappers_RoundTripAllSettings()
    {
        var configuration = new Configuration
        {
            Id = Guid.NewGuid(), Name = "Big", OwnerUserId = Guid.NewGuid(), BoardWidth = 7, BoardHeight = 6,
            GridSizeAndWinCondition = 4, GridStartPosX = 1, GridStartPosY = 2, GamePiecesPerPlayer = 6,
            RelocatePiecesAfterMoves = 5
        };

        var viaEntity = new ConfigurationEntityMapper().Map(new ConfigurationEntityMapper().Map(configuration))!;
        var dto = new ConfigurationDtoMapper().Map(configuration)!;
        var viaDto = new ConfigurationDtoMapper().Map(dto)!;

        Assert.Equal(configuration.ToGameConfig().ToJsonString(), viaEntity.ToGameConfig().ToJsonString());
        Assert.Equal(configuration.ToGameConfig().ToJsonString(), viaDto.ToGameConfig().ToJsonString());
        Assert.Equal(configuration.OwnerUserId, viaDto.OwnerUserId);
        Assert.False(dto.IsBuiltIn);
    }

    [Fact]
    public void AppUserMappers_RoundTrip()
    {
        var user = new AppUser { Id = Guid.NewGuid(), DisplayName = "alice", LastSeenAt = DateTime.UtcNow };

        var viaEntity = new AppUserEntityMapper().Map(new AppUserEntityMapper().Map(user))!;
        var viaDto = new AppUserDtoMapper().Map(new AppUserDtoMapper().Map(user))!;

        Assert.Equal((user.Id, user.DisplayName, user.LastSeenAt), (viaEntity.Id, viaEntity.DisplayName, viaEntity.LastSeenAt));
        Assert.Equal((user.Id, user.DisplayName, user.LastSeenAt), (viaDto.Id, viaDto.DisplayName, viaDto.LastSeenAt));
    }

    [Fact]
    public void Configuration_ToGameConfig_CopiesSettingsAndBuiltInMeansNoOwner()
    {
        var configuration = new Configuration
        {
            Name = "Classical", BoardWidth = 5, BoardHeight = 5, GridSizeAndWinCondition = 3, GamePiecesPerPlayer = 4,
            RelocatePiecesAfterMoves = 4
        };

        Assert.True(configuration.IsBuiltIn);
        Assert.Equal(new GameConfig { Name = "Classical" }.ToJsonString(), configuration.ToGameConfig().ToJsonString());
    }

    [Fact]
    public void IdentityMapper_ReturnsTheSameInstance()
    {
        var mapper = new IdentityMapper<AppUser>();
        var user = new AppUser { DisplayName = "x" };

        Assert.Same(user, mapper.Map(user));
    }
}
