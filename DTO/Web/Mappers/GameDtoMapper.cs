using Base.Contracts.DTO;
using Domain;

namespace DTO.Web.Mappers;

public class GameDtoMapper : IMapper<GameDto, Game>
{
    public GameDto? Map(Game? entity) => entity == null
        ? null
        : new GameDto(
            entity.Id,
            entity.Name,
            entity.ConfigurationId,
            entity.PlayerXUserId,
            entity.PlayerOUserId,
            entity.PlayerXDifficulty,
            entity.PlayerODifficulty,
            entity.Status,
            entity.State,
            entity.ConcurrencyToken,
            entity.UpdatedAt);

    public Game? Map(GameDto? entity)
    {
        if (entity == null)
        {
            return null;
        }

        // Game reads difficulties from its state, so the DTO's values are written into it.
        var state = entity.State.Clone();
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
            ConcurrencyToken = entity.ConcurrencyToken
        };
    }

    public IEnumerable<GameDto>? Map(IEnumerable<Game>? entities) => entities?.Select(e => Map(e)!);
    public IEnumerable<Game>? Map(IEnumerable<GameDto>? entities) => entities?.Select(e => Map(e)!);
}
