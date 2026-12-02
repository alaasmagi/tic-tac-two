using Base.Contracts.DTO;
using Domain;

namespace DTO.DataAccess.Mappers;

public class ConfigurationEntityMapper : IMapper<Configuration, ConfigurationEntity>
{
    public Configuration? Map(ConfigurationEntity? entity) => entity == null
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
            ConcurrencyToken = entity.ConcurrencyToken
        };

    public ConfigurationEntity? Map(Configuration? entity) => entity == null
        ? null
        : new ConfigurationEntity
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
            ConcurrencyToken = entity.ConcurrencyToken
        };

    public IEnumerable<Configuration>? Map(IEnumerable<ConfigurationEntity>? entities) => entities?.Select(e => Map(e)!);
    public IEnumerable<ConfigurationEntity>? Map(IEnumerable<Configuration>? entities) => entities?.Select(e => Map(e)!);
}
