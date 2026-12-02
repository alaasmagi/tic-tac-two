using Base.Contracts.DTO;
using Domain;

namespace DTO.Web.Mappers;

public class ConfigurationRequestDtoMapper : IMapper<ConfigurationRequestDto, Configuration>
{
    public ConfigurationRequestDto? Map(Configuration? entity) => entity == null
        ? null
        : new ConfigurationRequestDto(entity.Name, entity.BoardWidth, entity.BoardHeight,
            entity.GridSizeAndWinCondition, entity.GridStartPosX, entity.GridStartPosY, entity.GamePiecesPerPlayer,
            entity.RelocatePiecesAfterMoves);

    public Configuration? Map(ConfigurationRequestDto? entity) => entity == null
        ? null
        : new Configuration
        {
            Name = entity.Name,
            BoardWidth = entity.BoardWidth,
            BoardHeight = entity.BoardHeight,
            GridSizeAndWinCondition = entity.GridSizeAndWinCondition,
            GridStartPosX = entity.GridStartPosX,
            GridStartPosY = entity.GridStartPosY,
            GamePiecesPerPlayer = entity.GamePiecesPerPlayer,
            RelocatePiecesAfterMoves = entity.RelocatePiecesAfterMoves
        };

    public IEnumerable<ConfigurationRequestDto>? Map(IEnumerable<Configuration>? entities) => entities?.Select(e => Map(e)!);
    public IEnumerable<Configuration>? Map(IEnumerable<ConfigurationRequestDto>? entities) => entities?.Select(e => Map(e)!);
}
