using System.Diagnostics;
using Domain;

namespace GameBrain;

public class MinimaxAiStrategy(GameEngine engine, TimeSpan? timeBudget = null, int maxDepth = 10, Random? random = null)
    : IAiStrategy
{
    private const int WinScore = 1_000_000;
    private const int Infinity = int.MaxValue - 1;
    private const int MaxPly = 1_000;

    private readonly TimeSpan _timeBudget = timeBudget ?? TimeSpan.FromMilliseconds(500);
    private readonly Random _random = random ?? Random.Shared;

    public GameMove ChooseMove(GameState state, EGamePiece me)
    {
        if (state.NextMoveBy != me)
        {
            throw new ArgumentException($"It is {state.NextMoveBy}'s turn, not {me}'s", nameof(me));
        }

        var search = new Search(engine, Stopwatch.StartNew(), _timeBudget);
        var rootMoves = OrderRootMoves(state, me);
        if (rootMoves.Count == 0)
        {
            throw new InvalidOperationException("There is no legal move to choose from");
        }

        List<GameMove> bestMoves = [rootMoves[0].Move];
        for (var depth = 1; depth <= maxDepth; depth++)
        {
            search.CanAbort = depth > 1;
            int[] scores;
            try
            {
                scores = SearchRoot(search, rootMoves, depth);
            }
            catch (SearchTimeoutException)
            {
                break;
            }

            var bestScore = scores.Max();
            bestMoves = rootMoves.Where((_, i) => scores[i] == bestScore).Select(m => m.Move).ToList();
            rootMoves = rootMoves.Select((m, i) => (m, scores[i]))
                .OrderByDescending(x => x.Item2)
                .Select(x => x.m)
                .ToList();

            if (Math.Abs(bestScore) >= WinScore - MaxPly || search.IsTimeUp)
            {
                break;
            }
        }

        return bestMoves[_random.Next(bestMoves.Count)];
    }

    // The root window starts one below the best score so that equally good moves get exact scores.
    private static int[] SearchRoot(Search search, List<(GameMove Move, GameState Child)> rootMoves, int depth)
    {
        var scores = new int[rootMoves.Count];
        var best = -Infinity;
        for (var i = 0; i < rootMoves.Count; i++)
        {
            var alpha = best == -Infinity ? -Infinity : best - 1;
            scores[i] = -search.Negamax(rootMoves[i].Child, depth - 1, -Infinity, -alpha, 1);
            best = Math.Max(best, scores[i]);
        }

        return scores;
    }

    // Immediate wins first, then moves after which the opponent has no immediate win, then the rest.
    private List<(GameMove Move, GameState Child)> OrderRootMoves(GameState state, EGamePiece me)
    {
        var opponent = Opponent(me);
        return engine.GetLegalMoves(state)
            .Select(move => (Move: move, Child: Play(engine, state, move)))
            .OrderBy(m =>
            {
                var status = engine.GetStatus(m.Child);
                if (Winner(status) == me)
                {
                    return 0;
                }

                if (Winner(status) == opponent || OpponentCanWinNext(m.Child, opponent))
                {
                    return 2;
                }

                return 1;
            })
            .ToList();
    }

    private bool OpponentCanWinNext(GameState state, EGamePiece opponent) =>
        engine.GetLegalMoves(state).Any(m => Winner(engine.GetStatus(Play(engine, state, m))) == opponent);

    private static GameState Play(GameEngine engine, GameState state, GameMove move) =>
        engine.Apply(state, move).State ?? throw new InvalidOperationException($"Legal move {move} was rejected");

    private static EGamePiece Opponent(EGamePiece player) => player == EGamePiece.X ? EGamePiece.O : EGamePiece.X;

    private static EGamePiece Winner(EGameStatus status) => status switch
    {
        EGameStatus.XWins => EGamePiece.X,
        EGameStatus.OWins => EGamePiece.O,
        _ => EGamePiece.Empty
    };

    private class SearchTimeoutException : Exception;

    /// <summary>One search run: owns the clock and node counter so the strategy itself stays stateless.</summary>
    private class Search(GameEngine engine, Stopwatch stopwatch, TimeSpan timeBudget)
    {
        private const int LineWeight = 10;
        private const int ThreatBonus = 50;
        private const int DoubleThreatBonus = 300;

        private long _nodes;

        public bool CanAbort { get; set; }
        public bool IsTimeUp => stopwatch.Elapsed >= timeBudget;

        // Scores are from the point of view of the player to move in the given state.
        public int Negamax(GameState state, int depth, int alpha, int beta, int ply)
        {
            if (CanAbort && ++_nodes % 512 == 0 && IsTimeUp)
            {
                throw new SearchTimeoutException();
            }

            var status = engine.GetStatus(state);
            if (status != EGameStatus.UnFinished)
            {
                // Sooner wins score higher, later losses score less badly; a tie is neutral.
                var winner = Winner(status);
                if (winner == EGamePiece.Empty)
                {
                    return 0;
                }

                return winner == state.NextMoveBy ? WinScore - ply : -(WinScore - ply);
            }

            if (depth == 0)
            {
                return Evaluate(state, state.NextMoveBy);
            }

            var moves = engine.GetLegalMoves(state);
            if (moves.Count == 0)
            {
                return 0;
            }

            var mover = state.NextMoveBy;
            var children = moves.Select(m => Play(engine, state, m)).ToList();
            var ordered = depth > 1
                ? children.OrderByDescending(c => Winner(engine.GetStatus(c)) == mover ? Infinity : -Evaluate(c, c.NextMoveBy))
                : children.OrderByDescending(c => Winner(engine.GetStatus(c)) == mover);

            var best = -Infinity;
            foreach (var child in ordered)
            {
                var score = -Negamax(child, depth - 1, -beta, -alpha, ply + 1);
                best = Math.Max(best, score);
                alpha = Math.Max(alpha, best);
                if (alpha >= beta)
                {
                    break;
                }
            }

            return best;
        }

        private int Evaluate(GameState state, EGamePiece player) =>
            SideScore(state, player) - SideScore(state, Opponent(player));

        // Lines inside the grid that only this side occupies, weighted by how close they are to winning,
        // plus a bonus for one or more open threats, plus a little for pieces just outside the grid.
        private int SideScore(GameState state, EGamePiece player)
        {
            var size = state.GameConfiguration.GridSizeAndWinCondition;
            var grid = engine.GetGridPosition(state);
            var score = 0;
            var threats = 0;

            for (var line = 0; line < 2 * size + 2; line++)
            {
                var own = 0;
                var other = 0;
                for (var i = 0; i < size; i++)
                {
                    var (x, y) = line switch
                    {
                        _ when line < size => (grid.X + i, grid.Y + line),
                        _ when line < 2 * size => (grid.X + line - size, grid.Y + i),
                        _ when line == 2 * size => (grid.X + i, grid.Y + i),
                        _ => (grid.X + size - 1 - i, grid.Y + i)
                    };
                    var piece = state.GameBoard[x][y];
                    if (piece == player)
                    {
                        own++;
                    }
                    else if (piece != EGamePiece.Empty)
                    {
                        other++;
                    }
                }

                if (other > 0 || own == 0)
                {
                    continue;
                }

                score += LineWeight * own * own;
                if (own == size - 1)
                {
                    threats++;
                }
            }

            score += threats * ThreatBonus + (threats >= 2 ? DoubleThreatBonus : 0);

            for (var x = 0; x < state.GameBoard.Length; x++)
            {
                for (var y = 0; y < state.GameBoard[x].Length; y++)
                {
                    if (state.GameBoard[x][y] != player)
                    {
                        continue;
                    }

                    var distance = Math.Max(
                        Math.Max(grid.X - x, x - (grid.X + size - 1)),
                        Math.Max(grid.Y - y, y - (grid.Y + size - 1)));
                    if (distance > 0)
                    {
                        score += Math.Max(0, 3 - distance);
                    }
                }
            }

            return score;
        }
    }
}
