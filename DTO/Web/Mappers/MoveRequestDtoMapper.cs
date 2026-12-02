using Base.Contracts.DTO;
using Domain;
using GameBrain;

namespace DTO.Web.Mappers;

public class MoveRequestDtoMapper(MoveDtoMapper moveMapper) : IMapper<MoveRequestDto, GameMove>
{
    public MoveRequestDto? Map(GameMove? entity)
    {
        var move = entity == null ? null : moveMapper.Map(new AppliedMove(EGamePiece.Empty, entity));
        return move == null
            ? null
            : new MoveRequestDto(move.Type, move.X, move.Y, move.FromX, move.FromY, move.ToX, move.ToY, string.Empty);
    }

    public GameMove? Map(MoveRequestDto? entity) => entity == null
        ? null
        : moveMapper.Map(new MoveDto(null, entity.Type, entity.X, entity.Y, entity.FromX, entity.FromY, entity.ToX,
            entity.ToY))?.Move;

    public IEnumerable<MoveRequestDto>? Map(IEnumerable<GameMove>? entities) => entities?.Select(e => Map(e)!);
    public IEnumerable<GameMove>? Map(IEnumerable<MoveRequestDto>? entities) => entities?.Select(e => Map(e)!);
}
