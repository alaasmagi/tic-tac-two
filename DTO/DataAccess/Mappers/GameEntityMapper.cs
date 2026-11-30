using System.Text.Json;
using Base.Contracts.DTO;
using Domain;
using GameBrain;

namespace DTO.DataAccess.Mappers;

/// <summary>Maps Game to and from its row. Difficulty and status columns are written from the state on every save.</summary>
public class GameEntityMapper : IMapper<Game, GameEntity>
{
    public Game? Map(GameEntity? entity)
    {
        if (entity == null)
        {
            return null;
        }

        var state = JsonSerializer.Deserialize<GameState>(entity.State);
        if (state == null)
        {
            return null;
        }

        // The columns are the source of truth; the copies inside the JSON only feed the engine and AI.
        state.PlayerXDifficulty = entity.PlayerXDifficulty;
        state.PlayerODifficulty = entity.PlayerODifficulty;

        return new Game
        {
            Id = entity.Id,
            Name = entity.Name,
            ConfigurationId = entity.ConfigurationId,
            PlayerXUserId = entity.PlayerXUserId,
            PlayerOUserId = entity.PlayerOUserId,
            State = state,
            CreatedAt = entity.CreatedAt,
            CreatedBy = entity.CreatedBy,
            UpdatedAt = entity.UpdatedAt,
            UpdatedBy = entity.UpdatedBy,
            ConcurrencyToken = entity.ConcurrencyToken
        };
    }

    public GameEntity? Map(Game? entity) => entity == null
        ? null
        : new GameEntity
        {
            Id = entity.Id,
            Name = entity.Name,
            ConfigurationId = entity.ConfigurationId,
            PlayerXUserId = entity.PlayerXUserId,
            PlayerOUserId = entity.PlayerOUserId,
            PlayerXDifficulty = entity.PlayerXDifficulty,
            PlayerODifficulty = entity.PlayerODifficulty,
            State = entity.State.ToJsonString(),
            Status = entity.Status,
            CreatedAt = entity.CreatedAt,
            CreatedBy = entity.CreatedBy,
            UpdatedAt = entity.UpdatedAt,
            UpdatedBy = entity.UpdatedBy,
            ConcurrencyToken = entity.ConcurrencyToken
        };

    public IEnumerable<Game>? Map(IEnumerable<GameEntity>? entities) => entities?.Select(e => Map(e)!);
    public IEnumerable<GameEntity>? Map(IEnumerable<Game>? entities) => entities?.Select(e => Map(e)!);
}
