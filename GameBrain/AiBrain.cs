using System.Drawing;
using Domain;

namespace GameBrain;

public class AiBrain
{
    public static GameState AiMove(GameEngine engine, GameState gameState)
    {
        var allowedActions = engine.GetAllowedActions(gameState);
        var isUnlocked = allowedActions.TurnsUntilUnlock == 0;
        var piecesLeft = gameState.NextMoveBy == EGamePiece.X
            ? allowedActions.XPiecesLeft
            : allowedActions.OPiecesLeft;

        int randomChoice;
        do
        {
            randomChoice = isUnlocked switch
            {
                true => GenerateRandomNumber(0, 2),
                false => 0
            };
        } while (randomChoice == 0 && piecesLeft <= 0);

        return randomChoice switch
        {
            1 => MoveExistingButtonRandom(engine, gameState),
            2 => MoveTheGridRandom(engine, gameState),
            _ => PlaceButtonRandom(engine, gameState)
        };
    }

    private static GameState PlaceButtonRandom(GameEngine engine, GameState gameState)
    {
        Point coordinates;
        MoveResult result;

        do
        {
            coordinates = GenerateRandomCoordinates(gameState);
            result = engine.Apply(gameState, new GameMove.Place(coordinates.X, coordinates.Y));
        } while (!result.IsSuccess);

        var aiPlacedPieces = gameState.NextMoveBy == EGamePiece.X
            ? result.State.AiPlacedXPieces
            : result.State.AiPlacedOPieces;
        aiPlacedPieces.Add(new Point(coordinates.X, coordinates.Y));

        return result.State;
    }

    private static GameState MoveTheGridRandom(GameEngine engine, GameState gameState)
    {
        Point coordinates;
        MoveResult result;
        do
        {
            coordinates = GenerateRandomGridCoordinates(engine, gameState);
            result = engine.Apply(gameState, new GameMove.MoveGrid(coordinates.X, coordinates.Y));
        } while (!result.IsSuccess);

        return result.State;
    }

    private static GameState MoveExistingButtonRandom(GameEngine engine, GameState gameState)
    {
        Point previousCoords;
        Point nextCoords;
        int buttonListIndex;
        MoveResult result;
        var aiPlacedPieces = gameState.NextMoveBy == EGamePiece.X
            ? gameState.AiPlacedXPieces
            : gameState.AiPlacedOPieces;

        do
        {
            buttonListIndex = GenerateRandomNumber(0, aiPlacedPieces.Count - 1);
            previousCoords = aiPlacedPieces[buttonListIndex];
            nextCoords = GenerateRandomCoordinates(gameState);
            result = engine.Apply(gameState,
                new GameMove.Relocate(previousCoords.X, previousCoords.Y, nextCoords.X, nextCoords.Y));
        } while (!result.IsSuccess);

        var newAiPlacedPieces = gameState.NextMoveBy == EGamePiece.X
            ? result.State.AiPlacedXPieces
            : result.State.AiPlacedOPieces;
        newAiPlacedPieces.RemoveAt(buttonListIndex);
        newAiPlacedPieces.Add(new Point(nextCoords.X, nextCoords.Y));

        return result.State;
    }

    private static Point GenerateRandomCoordinates(GameState gameState)
    {
        Point generatedCoords = new Point();
        do
        {
            generatedCoords.X = GenerateRandomNumber(0 , gameState.GameConfiguration.BoardWidth - 1);
            generatedCoords.Y = GenerateRandomNumber(0, gameState.GameConfiguration.BoardHeight - 1);
        } while (gameState.GameBoard[generatedCoords.X][generatedCoords.Y] != EGamePiece.Empty);

        return generatedCoords;
    }

    private static Point GenerateRandomGridCoordinates(GameEngine engine, GameState gameState)
    {
        Point generatedCoords = new Point();
        do
        {
            generatedCoords.X = GenerateRandomNumber(0, gameState.GameConfiguration.BoardWidth -
                                                      gameState.GameConfiguration.GridSizeAndWinCondition);
            generatedCoords.Y = GenerateRandomNumber(0, gameState.GameConfiguration.BoardHeight -
                                                      gameState.GameConfiguration.GridSizeAndWinCondition);

        } while (generatedCoords == engine.GetGridPosition(gameState));

        return generatedCoords;
    }

    private static int GenerateRandomNumber(int min, int max)
    {
        Random random = new Random();
        return random.Next(min, max + 1);
    }
}
