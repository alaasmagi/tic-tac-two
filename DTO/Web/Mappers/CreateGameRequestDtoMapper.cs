using Base.Contracts.DTO;
using Domain;

namespace DTO.Web.Mappers;

public class CreateGameRequestDtoMapper : IMapper<CreateGameRequestDto, GameSetup>
{
    public CreateGameRequestDto? Map(GameSetup? entity) => entity == null
        ? null
        : new CreateGameRequestDto(entity.Name, entity.ConfigurationId, entity.Mode, entity.PlayerXDifficulty,
            entity.PlayerODifficulty);

    public GameSetup? Map(CreateGameRequestDto? entity) => entity == null
        ? null
        : new GameSetup(entity.Name, entity.ConfigurationId, entity.Mode, entity.PlayerXDifficulty,
            entity.PlayerODifficulty);

    public IEnumerable<CreateGameRequestDto>? Map(IEnumerable<GameSetup>? entities) => entities?.Select(e => Map(e)!);
    public IEnumerable<GameSetup>? Map(IEnumerable<CreateGameRequestDto>? entities) => entities?.Select(e => Map(e)!);
}
