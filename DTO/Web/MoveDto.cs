using GameBrain;

namespace DTO.Web;

/// <summary>
/// A move: Type is "place" (X, Y), "moveGrid" (X, Y = new top-left corner) or "relocate" (FromX, FromY, ToX, ToY).
/// Piece is who made it; it is set on moves the server reports and ignored on requests.
/// </summary>
public record MoveDto(EGamePiece? Piece, string Type, int? X, int? Y, int? FromX, int? FromY, int? ToX, int? ToY);
