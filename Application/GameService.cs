using Base.Application;
using Base.Contracts.DataAccess;
using Base.Contracts.DTO;
using Base.DTO;
using Base.Exception;
using Contracts.Application;
using Contracts.DataAccess;
using Domain;
using GameBrain;

namespace Application;

public class GameService(
    IBaseUow serviceUow,
    IGameRepository serviceRepository,
    IMapper<Game, Game> serviceMapper,
    IConfigurationRepository configurationRepository,
    IAppUserRepository appUserRepository,
    GameEngine engine,
    AiStrategyFactory strategyFactory)
    : BaseService<Game, Game, IGameRepository>(serviceUow, serviceRepository, serviceMapper), IGameService
{
    public Task<IMethodResponse<IEnumerable<Game>>> GetAllForUserAsync(Guid userId) =>
        ServiceRepository.GetAllForUserAsync(userId);

    public async Task<IMethodResponse<IEnumerable<GameSnapshot>>> GetSnapshotsForUserAsync(Guid userId,
        EGameStatus? status)
    {
        var games = await ServiceRepository.GetAllForUserAsync(userId);
        if (!games.Successful)
        {
            return MethodResponse<IEnumerable<GameSnapshot>>.Failure(games.Error!);
        }

        var snapshots = new List<GameSnapshot>();
        foreach (var game in games.Value!.Where(g => status == null || g.Status == status))
        {
            snapshots.Add(await BuildSnapshotAsync(game, userId, []));
        }

        return MethodResponse<IEnumerable<GameSnapshot>>.Success(snapshots);
    }

    public async Task<IMethodResponse<GameSnapshot>> GetSnapshotAsync(Guid id, Guid userId, bool canViewAll)
    {
        var game = await ServiceRepository.GetByIdAsync(id);
        if (!game.Successful)
        {
            return MethodResponse<GameSnapshot>.Failure(game.Error!);
        }

        if (!game.Value!.IsParticipant(userId) && !canViewAll)
        {
            return Forbidden<GameSnapshot>();
        }

        return MethodResponse<GameSnapshot>.Success(await BuildSnapshotAsync(game.Value, userId, []));
    }

    // The creator is player X; computer players default to Easy when no difficulty is given.
    public async Task<IMethodResponse<GameSnapshot>> StartAsync(GameSetup setup, Guid userId)
    {
        var rule = setup.Validate();
        if (rule != null)
        {
            return Failure<GameSnapshot>(GameErrorCodes.ValidationFailed, rule);
        }

        var configuration = await configurationRepository.GetByIdAsync(setup.ConfigurationId);
        if (!configuration.Successful || !configuration.Value!.IsVisibleTo(userId))
        {
            return Failure<GameSnapshot>(GameErrorCodes.ValidationFailed, "Unknown configuration");
        }

        var state = engine.CreateInitialState(configuration.Value.ToGameConfig());
        state.PlayerXDifficulty = setup.Mode == EGameMode.AiVsAi ? setup.PlayerXDifficulty ?? EAiDifficulty.Easy : null;
        state.PlayerODifficulty = setup.Mode is EGameMode.PlayerVsAi or EGameMode.AiVsAi
            ? setup.PlayerODifficulty ?? EAiDifficulty.Easy
            : null;

        var created = await CreateAsync(new Game
        {
            Name = setup.Name,
            ConfigurationId = configuration.Value.Id,
            PlayerXUserId = setup.Mode == EGameMode.AiVsAi ? null : userId,
            State = state
        }, userId);
        if (!created.Successful)
        {
            return MethodResponse<GameSnapshot>.Failure(created.Error!);
        }

        return MethodResponse<GameSnapshot>.Success(await BuildSnapshotAsync(created.Value!, userId, []));
    }

    public async Task<IMethodResponse<GameSnapshot>> JoinAsync(Guid id, Guid userId)
    {
        var game = await ServiceRepository.GetByIdAsync(id);
        if (!game.Successful)
        {
            return MethodResponse<GameSnapshot>.Failure(game.Error!);
        }

        if (!game.Value!.CanBeJoinedBy(userId))
        {
            return Failure<GameSnapshot>(GameErrorCodes.InvalidOperation,
                "Only an open player-vs-player game of another user can be joined");
        }

        game.Value.PlayerOUserId = userId;
        // Two users joining at once: the second save fails the concurrency check instead of overwriting the first.
        var updated = await UpdateAsync(id, game.Value, game.Value.ConcurrencyToken, userId);
        if (!updated.Successful)
        {
            return MethodResponse<GameSnapshot>.Failure(updated.Error!);
        }

        return MethodResponse<GameSnapshot>.Success(await BuildSnapshotAsync(updated.Value!, userId, []));
    }

    // Load, apply, let the computer reply, and save once: the whole turn is one unit of work.
    public async Task<IMethodResponse<GameSnapshot>> PlayMoveAsync(Guid id, Guid userId, GameMove move,
        string expectedVersion)
    {
        var loaded = await ServiceRepository.GetByIdAsync(id);
        if (!loaded.Successful)
        {
            return MethodResponse<GameSnapshot>.Failure(loaded.Error!);
        }

        var game = loaded.Value!;
        if (!game.IsParticipant(userId))
        {
            return Forbidden<GameSnapshot>();
        }

        if (game.ConcurrencyToken != expectedVersion)
        {
            return Failure<GameSnapshot>(ErrorDefaults.Codes.ConcurrencyConflict,
                ErrorDefaults.Messages.ConcurrencyConflict);
        }

        if (game.Status != EGameStatus.UnFinished)
        {
            return Failure<GameSnapshot>(GameErrorCodes.InvalidOperation, "The game is already finished");
        }

        var piece = game.PieceOf(userId);
        if (piece == EGamePiece.Empty || piece != game.State.NextMoveBy)
        {
            return Failure<GameSnapshot>(GameErrorCodes.NotYourTurn, "It is not your turn");
        }

        var result = engine.Apply(game.State, move);
        if (!result.IsSuccess)
        {
            return Failure<GameSnapshot>(GameErrorCodes.IllegalMove, result.Error);
        }

        var applied = new List<AppliedMove> { new(piece, move) };
        var state = result.State;
        while (engine.GetStatus(state) == EGameStatus.UnFinished && state.GetDifficulty(state.NextMoveBy) != null)
        {
            state = PlayComputerMove(state, applied);
        }

        return await SaveTurnAsync(game, state, expectedVersion, userId, applied);
    }

    public async Task<IMethodResponse<GameSnapshot>> AdvanceAsync(Guid id, Guid userId)
    {
        var loaded = await ServiceRepository.GetByIdAsync(id);
        if (!loaded.Successful)
        {
            return MethodResponse<GameSnapshot>.Failure(loaded.Error!);
        }

        var game = loaded.Value!;
        if (!game.IsParticipant(userId))
        {
            return Forbidden<GameSnapshot>();
        }

        if (game.Mode != EGameMode.AiVsAi || game.Status != EGameStatus.UnFinished)
        {
            return Failure<GameSnapshot>(GameErrorCodes.InvalidOperation,
                "Only an unfinished computer-vs-computer game can be advanced");
        }

        var applied = new List<AppliedMove>();
        var state = PlayComputerMove(game.State, applied);
        return await SaveTurnAsync(game, state, game.ConcurrencyToken, userId, applied);
    }

    public async Task<IMethodResponse<bool>> RemoveForParticipantAsync(Guid id, Guid userId, string? expectedVersion)
    {
        var game = await ServiceRepository.GetByIdAsync(id);
        if (!game.Successful)
        {
            return MethodResponse<bool>.Failure(game.Error!);
        }

        return game.Value!.IsParticipant(userId)
            ? await RemoveAsync(id, expectedVersion, userId)
            : Forbidden<bool>();
    }

    private GameState PlayComputerMove(GameState state, List<AppliedMove> applied)
    {
        var piece = state.NextMoveBy;
        var move = strategyFactory.Create(state.GetDifficulty(piece)!.Value).ChooseMove(state, piece);
        var result = engine.Apply(state, move);
        if (!result.IsSuccess)
        {
            throw new BaseException("AI_ILLEGAL_MOVE", $"The computer chose an illegal move {move}: {result.Error}");
        }

        applied.Add(new AppliedMove(piece, move));
        return result.State;
    }

    private async Task<IMethodResponse<GameSnapshot>> SaveTurnAsync(Game game, GameState state, string expectedVersion,
        Guid userId, IReadOnlyList<AppliedMove> applied)
    {
        game.State = state;
        var saved = await UpdateAsync(game.Id, game, expectedVersion, userId);
        if (!saved.Successful)
        {
            return MethodResponse<GameSnapshot>.Failure(saved.Error!);
        }

        return MethodResponse<GameSnapshot>.Success(await BuildSnapshotAsync(saved.Value!, userId, applied));
    }

    private async Task<GameSnapshot> BuildSnapshotAsync(Game game, Guid viewerUserId, IReadOnlyList<AppliedMove> moves)
    {
        var configuration = await configurationRepository.GetByIdAsync(game.ConfigurationId);
        return new GameSnapshot(
            game,
            configuration.Value!,
            await FindUserAsync(game.PlayerXUserId),
            await FindUserAsync(game.PlayerOUserId),
            viewerUserId,
            engine.GetAllowedActions(game.State),
            engine.GetGridPosition(game.State),
            moves);
    }

    private async Task<AppUser?> FindUserAsync(Guid? userId)
    {
        if (userId == null)
        {
            return null;
        }

        var user = await appUserRepository.GetByIdAsync(userId.Value);
        return user.Successful ? user.Value : null;
    }

    private IMethodResponse<T> Failure<T>(string code, string message) =>
        MethodResponse<T>.Failure(CreateError(code, message));

    private IMethodResponse<T> Forbidden<T>() =>
        Failure<T>(ErrorDefaults.Codes.Forbidden, ErrorDefaults.Messages.Forbidden);
}
