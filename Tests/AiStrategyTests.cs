using System.Diagnostics;
using Domain;
using GameBrain;

namespace Tests;

public class AiStrategyTests
{
    private readonly GameEngine _engine = new();

    private static GameConfig Config(int startX = 0, int startY = 0, int pieces = 4, int relocateAfter = 4) => new()
    {
        Name = "Test",
        BoardWidth = 5,
        BoardHeight = 5,
        GridSizeAndWinCondition = 3,
        GridStartPosX = startX,
        GridStartPosY = startY,
        GamePiecesPerPlayer = pieces,
        RelocatePiecesAfterMoves = relocateAfter
    };

    private MinimaxAiStrategy Minimax(int budgetMs = 500) =>
        new(_engine, TimeSpan.FromMilliseconds(budgetMs), random: new Random(1));

    private GameState Play(GameConfig config, params (int X, int Y)[] placements)
    {
        var state = _engine.CreateInitialState(config);
        foreach (var (x, y) in placements)
        {
            state = _engine.Apply(state, new GameMove.Place(x, y)).State!;
        }

        return state;
    }

    // Positions reached by random play, from the opening to well after moves unlock.
    private IEnumerable<GameState> RandomPositions(int games, int seed)
    {
        var random = new Random(seed);
        var strategy = new RandomAiStrategy(_engine, random);
        for (var game = 0; game < games; game++)
        {
            var state = _engine.CreateInitialState(Config(relocateAfter: random.Next(0, 6)));
            for (var turn = 0; turn < 30 && _engine.GetStatus(state) == EGameStatus.UnFinished; turn++)
            {
                yield return state;
                state = _engine.Apply(state, strategy.ChooseMove(state, state.NextMoveBy)).State!;
            }
        }
    }

    [Fact]
    public void Factory_MapsEasyToRandomAndHardToMinimax()
    {
        var factory = new AiStrategyFactory(_engine);

        Assert.IsType<RandomAiStrategy>(factory.Create(EAiDifficulty.Easy));
        Assert.IsType<MinimaxAiStrategy>(factory.Create(EAiDifficulty.Hard));
        Assert.Equal(0, (int)EAiDifficulty.Easy);
    }

    [Fact]
    public void Random_OnlyReturnsLegalMoves()
    {
        var strategy = new RandomAiStrategy(_engine, new Random(7));

        foreach (var state in RandomPositions(games: 100, seed: 3))
        {
            Assert.Contains(strategy.ChooseMove(state, state.NextMoveBy), _engine.GetLegalMoves(state));
        }
    }

    [Fact]
    public void Random_NeverMovesTheGridOntoItself()
    {
        var strategy = new RandomAiStrategy(_engine, new Random(7));

        foreach (var state in RandomPositions(games: 100, seed: 4))
        {
            var move = strategy.ChooseMove(state, state.NextMoveBy);
            var grid = _engine.GetGridPosition(state);
            Assert.False(move is GameMove.MoveGrid g && g.X == grid.X && g.Y == grid.Y);
        }
    }

    [Fact]
    public void Minimax_TakesImmediateWin()
    {
        var state = Play(Config(), (0, 0), (4, 4), (1, 0), (4, 3));

        Assert.Equal(new GameMove.Place(2, 0), Minimax().ChooseMove(state, EGamePiece.X));
    }

    [Fact]
    public void Minimax_BlocksOpponentsImmediateWin()
    {
        var state = Play(Config(), (0, 0), (4, 4), (1, 0));

        Assert.Equal(new GameMove.Place(2, 0), Minimax().ChooseMove(state, EGamePiece.O));
    }

    [Fact]
    public void Minimax_FindsWinThatRequiresMovingTheGrid()
    {
        // X's column at x = 3 lies outside the grid at (0, 0); no placement can complete a line inside it.
        var state = Play(Config(), (3, 0), (4, 0), (3, 1), (4, 1), (3, 2), (0, 4));

        var move = Minimax().ChooseMove(state, EGamePiece.X);

        Assert.IsType<GameMove.MoveGrid>(move);
        Assert.Equal(EGameStatus.XWins, _engine.GetStatus(_engine.Apply(state, move).State!));
    }

    [Fact]
    public void Minimax_FindsWinViaRelocation()
    {
        // X is out of pieces, so the only way to finish the top row is to move the piece at (3, 3).
        var state = Play(Config(pieces: 3), (0, 0), (4, 0), (1, 0), (4, 1), (3, 3), (4, 4));

        var move = Minimax().ChooseMove(state, EGamePiece.X);

        Assert.Equal(new GameMove.Relocate(3, 3, 2, 0), move);
        Assert.Equal(EGameStatus.XWins, _engine.GetStatus(_engine.Apply(state, move).State!));
    }

    [Fact]
    public void Minimax_NeverReturnsIllegalMove()
    {
        var strategy = Minimax(budgetMs: 20);

        foreach (var state in RandomPositions(games: 10, seed: 5))
        {
            Assert.Contains(strategy.ChooseMove(state, state.NextMoveBy), _engine.GetLegalMoves(state));
        }
    }

    [Fact]
    public void Minimax_RespectsTimeBudget()
    {
        var state = RandomPositions(games: 1, seed: 6).Skip(8).First();
        var strategy = new MinimaxAiStrategy(_engine, TimeSpan.FromMilliseconds(100), maxDepth: 50, new Random(1));

        var stopwatch = Stopwatch.StartNew();
        strategy.ChooseMove(state, state.NextMoveBy);

        // Margin covers root move ordering and depth 1, which always complete.
        Assert.InRange(stopwatch.ElapsedMilliseconds, 0, 100 + 150);
    }

    [Fact]
    public void Minimax_SameSeedPlaysTheSameMove()
    {
        var state = _engine.CreateInitialState(Config());

        var first = new MinimaxAiStrategy(_engine, maxDepth: 2, random: new Random(42)).ChooseMove(state, EGamePiece.X);
        var second = new MinimaxAiStrategy(_engine, maxDepth: 2, random: new Random(42)).ChooseMove(state, EGamePiece.X);

        Assert.Equal(first, second);
    }

    [Fact]
    public void Minimax_WhenNotItsTurn_Throws()
    {
        var state = _engine.CreateInitialState(Config());

        Assert.Throws<ArgumentException>(() => Minimax().ChooseMove(state, EGamePiece.O));
    }
}
