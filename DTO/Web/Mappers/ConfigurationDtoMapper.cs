using Base.Contracts.DTO;
using Domain;

namespace DTO.Web.Mappers;

public class ConfigurationDtoMapper : IMapper<ConfigurationDto, Configuration>
{
    public ConfigurationDto? Map(Configuration? entity) => entity == null
        ? null
        : new ConfigurationDto(
            entity.Id,
            entity.Name,
            entity.OwnerUserId,
            entity.BoardWidth,
            entity.BoardHeight,
            entity.GridSizeAndWinCondition,
            entity.GridStartPosX,
            entity.GridStartPosY,
            entity.GamePiecesPerPlayer,
            entity.RelocatePiecesAfterMoves,
            entity.ConcurrencyToken);

    public Configuration? Map(ConfigurationDto? entity) => entity == null
        ? null
        : new Configuration
        {
            Id = entity.Id,
            Name = entity.Name,
            OwnerUserId = entity.OwnerUserId,
            BoardWidth = entity.BoardWidth,
            BoardHeight = entity.BoardHeight,
            GridSizeAndWinCondition = entity.GridSizeAndWinCondition,
            GridStartPosX = entity.GridStartPosX,
            GridStartPosY = entity.GridStartPosY,
            GamePiecesPerPlayer = entity.GamePiecesPerPlayer,
            RelocatePiecesAfterMoves = entity.RelocatePiecesAfterMoves,
            ConcurrencyToken = entity.Version
        };

    public IEnumerable<ConfigurationDto>? Map(IEnumerable<Configuration>? entities) => entities?.Select(e => Map(e)!);
    public IEnumerable<Configuration>? Map(IEnumerable<ConfigurationDto>? entities) => entities?.Select(e => Map(e)!);
}
