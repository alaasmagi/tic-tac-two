using Domain;

namespace GameBrain;

public class RandomAiStrategy(GameEngine engine, Random? random = null) : IAiStrategy
{
    private readonly Random _random = random ?? Random.Shared;

    public GameMove ChooseMove(GameState state, EGamePiece me)
    {
        var currentGrid = engine.GetGridPosition(state);
        var moves = engine.GetLegalMoves(state)
            .Where(m => m is not GameMove.MoveGrid g || g.X != currentGrid.X || g.Y != currentGrid.Y)
            .ToList();
        if (moves.Count == 0)
        {
            throw new InvalidOperationException("There is no legal move to choose from");
        }

        var isUnlocked = engine.GetAllowedActions(state).TurnsUntilUnlock == 0;
        List<GameMove> candidates;
        do
        {
            var choice = isUnlocked ? _random.Next(0, 3) : 0;
            candidates = choice switch
            {
                1 => moves.Where(m => m is GameMove.Relocate).ToList(),
                2 => moves.Where(m => m is GameMove.MoveGrid).ToList(),
                _ => moves.Where(m => m is GameMove.Place).ToList()
            };
        } while (candidates.Count == 0);

        return candidates[_random.Next(candidates.Count)];
    }
}
