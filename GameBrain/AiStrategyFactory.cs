using Domain;

namespace GameBrain;

public class AiStrategyFactory(GameEngine engine)
{
    public IAiStrategy Create(EAiDifficulty difficulty) => difficulty switch
    {
        EAiDifficulty.Easy => new RandomAiStrategy(engine),
        EAiDifficulty.Hard => new MinimaxAiStrategy(engine),
        _ => throw new ArgumentOutOfRangeException(nameof(difficulty), difficulty, null)
    };
}
