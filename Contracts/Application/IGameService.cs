using Base.Contracts.Application;
using Base.Contracts.DTO;
using Domain;
using GameBrain;

namespace Contracts.Application;

/// <summary>Games for one user: only participants may see or change a game, unless they may view all games.</summary>
public interface IGameService : IBaseService<Game>
{
    Task<IMethodResponse<IEnumerable<Game>>> GetAllForUserAsync(Guid userId);
    Task<IMethodResponse<IEnumerable<GameSnapshot>>> GetSnapshotsForUserAsync(Guid userId, EGameStatus? status);
    Task<IMethodResponse<GameSnapshot>> GetSnapshotAsync(Guid id, Guid userId, bool canViewAll);
    Task<IMethodResponse<GameSnapshot>> StartAsync(GameSetup setup, Guid userId);
    Task<IMethodResponse<GameSnapshot>> JoinAsync(Guid id, Guid userId);
    Task<IMethodResponse<GameSnapshot>> PlayMoveAsync(Guid id, Guid userId, GameMove move, string expectedVersion);
    Task<IMethodResponse<GameSnapshot>> AdvanceAsync(Guid id, Guid userId);
    Task<IMethodResponse<bool>> RemoveForParticipantAsync(Guid id, Guid userId, string? expectedVersion);
}
