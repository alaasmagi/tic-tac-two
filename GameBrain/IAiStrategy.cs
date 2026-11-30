using Domain;

namespace GameBrain;

public interface IAiStrategy
{
    GameMove ChooseMove(GameState state, EGamePiece me);
}
