using Base.Contracts.DTO;
using Domain;
using GameBrain;

namespace DTO.Web.Mappers;

public class MoveDtoMapper : IMapper<MoveDto, AppliedMove>
{
    public const string Place = "place";
    public const string MoveGrid = "moveGrid";
    public const string Relocate = "relocate";

    public MoveDto? Map(AppliedMove? entity) => entity?.Move switch
    {
        GameMove.Place p => new MoveDto(entity.Piece, Place, p.X, p.Y, null, null, null, null),
        GameMove.MoveGrid g => new MoveDto(entity.Piece, MoveGrid, g.X, g.Y, null, null, null, null),
        GameMove.Relocate r => new MoveDto(entity.Piece, Relocate, null, null, r.FromX, r.FromY, r.ToX, r.ToY),
        _ => null
    };

    // A move request without the coordinates its type needs cannot be mapped (null = MAP_FAILED).
    public AppliedMove? Map(MoveDto? entity)
    {
        GameMove? move = entity?.Type switch
        {
            Place when entity is { X: { } x, Y: { } y } => new GameMove.Place(x, y),
            MoveGrid when entity is { X: { } x, Y: { } y } => new GameMove.MoveGrid(x, y),
            Relocate when entity is { FromX: { } fx, FromY: { } fy, ToX: { } tx, ToY: { } ty } =>
                new GameMove.Relocate(fx, fy, tx, ty),
            _ => null
        };

        return move == null ? null : new AppliedMove(entity!.Piece ?? EGamePiece.Empty, move);
    }

    public IEnumerable<MoveDto>? Map(IEnumerable<AppliedMove>? entities) => entities?.Select(e => Map(e)!);
    public IEnumerable<AppliedMove>? Map(IEnumerable<MoveDto>? entities) => entities?.Select(e => Map(e)!);
}
