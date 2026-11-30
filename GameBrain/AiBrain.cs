using Domain;

namespace GameBrain;

public class AiBrain(GameEngine engine, AiStrategyFactory strategyFactory)
{
    public GameState AiMove(GameState gameState)
    {
        var difficulty = gameState.GetDifficulty(gameState.NextMoveBy)
                         ?? throw new InvalidOperationException($"{gameState.NextMoveBy} is not a computer player");
        var move = strategyFactory.Create(difficulty).ChooseMove(gameState, gameState.NextMoveBy);
        var result = engine.Apply(gameState, move);
        if (!result.IsSuccess)
        {
            throw new InvalidOperationException($"AI chose an illegal move {move}: {result.Error}");
        }

        return result.State;
    }
}
