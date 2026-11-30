using System.Drawing;
using Domain;

namespace GameBrain;

/// <summary>Pure tic-tac-two rules. Methods never mutate the state they are given.</summary>
public class GameEngine
{
    public GameState CreateInitialState(GameConfig config)
    {
        var gameBoard = new EGamePiece[config.BoardWidth][];
        var gameGrid = new EGameGrid[config.BoardWidth][];
        for (var i = 0; i < config.BoardWidth; i++)
        {
            gameBoard[i] = new EGamePiece[config.BoardHeight];
            gameGrid[i] = new EGameGrid[config.BoardHeight];
        }

        var state = new GameState(gameBoard, gameGrid, config, EGameStatus.UnFinished);

        // Placing the initial grid counts as a turn, so X starts. If the grid doesn't fit, O starts without a grid.
        if (GridFits(state, config.GridStartPosX, config.GridStartPosY))
        {
            PlaceGrid(state, config.GridStartPosX, config.GridStartPosY);
            state.NextMoveBy = EGamePiece.X;
        }

        return state;
    }

    public GameState Reset(GameState state)
    {
        var reset = state.Clone();
        if (GridFits(reset, 0, 0))
        {
            PlaceGrid(reset, 0, 0);
        }

        reset.GameBoard = reset.GameBoard.Select(column => new EGamePiece[column.Length]).ToArray();
        reset.NextMoveBy = EGamePiece.O;
        reset.XPiecesCount = 0;
        reset.OPiecesCount = 0;
        reset.CurrentStatus = EGameStatus.UnFinished;
        return reset;
    }

    public EGameStatus GetStatus(GameState state) => state.CurrentStatus;

    public IReadOnlyList<GameMove> GetLegalMoves(GameState state)
    {
        var moves = new List<GameMove>();
        if (state.CurrentStatus != EGameStatus.UnFinished)
        {
            return moves;
        }

        var emptyCells = Cells(state).Where(c => state.GameBoard[c.X][c.Y] == EGamePiece.Empty).ToList();

        if (PiecesLeft(state, state.NextMoveBy) > 0)
        {
            moves.AddRange(emptyCells.Select(c => new GameMove.Place(c.X, c.Y)));
        }

        if (!IsUnlocked(state))
        {
            return moves;
        }

        var gridSize = state.GameConfiguration.GridSizeAndWinCondition;
        for (var x = 0; x + gridSize <= DimX(state); x++)
        {
            for (var y = 0; y + gridSize <= DimY(state); y++)
            {
                moves.Add(new GameMove.MoveGrid(x, y));
            }
        }

        foreach (var from in Cells(state).Where(c => state.GameBoard[c.X][c.Y] == state.NextMoveBy))
        {
            moves.AddRange(emptyCells.Select(to => new GameMove.Relocate(from.X, from.Y, to.X, to.Y)));
        }

        return moves;
    }

    public MoveResult Apply(GameState state, GameMove move)
    {
        if (state.CurrentStatus != EGameStatus.UnFinished)
        {
            return MoveResult.Failure("The game is already finished");
        }

        var error = move switch
        {
            GameMove.Place place => ValidatePlace(state, place),
            GameMove.MoveGrid moveGrid => ValidateMoveGrid(state, moveGrid),
            GameMove.Relocate relocate => ValidateRelocate(state, relocate),
            _ => throw new ArgumentOutOfRangeException(nameof(move))
        };
        if (error != null)
        {
            return MoveResult.Failure(error);
        }

        var next = state.Clone();
        switch (move)
        {
            case GameMove.Place place:
                if (next.NextMoveBy == EGamePiece.X)
                {
                    next.XPiecesCount++;
                }
                else
                {
                    next.OPiecesCount++;
                }
                next.GameBoard[place.X][place.Y] = next.NextMoveBy;
                break;
            case GameMove.MoveGrid moveGrid:
                PlaceGrid(next, moveGrid.X, moveGrid.Y);
                break;
            case GameMove.Relocate relocate:
                next.GameBoard[relocate.FromX][relocate.FromY] = EGamePiece.Empty;
                next.GameBoard[relocate.ToX][relocate.ToY] = next.NextMoveBy;
                break;
        }

        next.NextMoveBy = next.NextMoveBy == EGamePiece.X ? EGamePiece.O : EGamePiece.X;
        next.CurrentStatus = GameWinChecker.GetStatus(next.GameBoard, GetGridPosition(next),
            next.GameConfiguration.GridSizeAndWinCondition);
        return MoveResult.Success(next);
    }

    public AllowedActions GetAllowedActions(GameState state)
    {
        var moves = GetLegalMoves(state);
        var placed = state.XPiecesCount + state.OPiecesCount;

        return new AllowedActions(
            state.CurrentStatus,
            state.NextMoveBy,
            PiecesLeft(state, EGamePiece.X),
            PiecesLeft(state, EGamePiece.O),
            moves.Any(m => m is GameMove.Place),
            moves.Any(m => m is GameMove.MoveGrid),
            moves.Any(m => m is GameMove.Relocate),
            Math.Max(0, state.GameConfiguration.RelocatePiecesAfterMoves + 1 - placed));
    }

    public Point GetGridPosition(GameState state)
    {
        foreach (var cell in Cells(state))
        {
            if (state.GameGrid[cell.X][cell.Y] == EGameGrid.Grid)
            {
                return cell;
            }
        }

        // No grid on the board (it didn't fit at the start position).
        return new Point(0, 0);
    }

    private static string? ValidatePlace(GameState state, GameMove.Place place)
    {
        if (!IsOnBoard(state, place.X, place.Y))
        {
            return "Coordinates are outside the board";
        }

        if (state.GameBoard[place.X][place.Y] != EGamePiece.Empty)
        {
            return "This place is already occupied";
        }

        if (PiecesLeft(state, state.NextMoveBy) <= 0)
        {
            return $"{state.NextMoveBy} is out of pieces";
        }

        return null;
    }

    private static string? ValidateMoveGrid(GameState state, GameMove.MoveGrid moveGrid)
    {
        if (!IsUnlocked(state))
        {
            return "The grid can't be moved yet";
        }

        if (!GridFits(state, moveGrid.X, moveGrid.Y))
        {
            return "The grid doesn't fit on the board at this position";
        }

        return null;
    }

    private static string? ValidateRelocate(GameState state, GameMove.Relocate relocate)
    {
        if (!IsUnlocked(state))
        {
            return $"{state.NextMoveBy} can't move pieces yet";
        }

        if (!IsOnBoard(state, relocate.FromX, relocate.FromY) || !IsOnBoard(state, relocate.ToX, relocate.ToY))
        {
            return "Coordinates are outside the board";
        }

        if (state.GameBoard[relocate.FromX][relocate.FromY] != state.NextMoveBy)
        {
            return $"There is no {state.NextMoveBy} piece to move";
        }

        if (state.GameBoard[relocate.ToX][relocate.ToY] != EGamePiece.Empty)
        {
            return "This place is already occupied";
        }

        return null;
    }

    // Grid moves and relocation unlock once strictly more pieces than the threshold have been placed.
    private static bool IsUnlocked(GameState state) =>
        state.XPiecesCount + state.OPiecesCount > state.GameConfiguration.RelocatePiecesAfterMoves;

    private static int PiecesLeft(GameState state, EGamePiece player) =>
        state.GameConfiguration.GamePiecesPerPlayer -
        (player == EGamePiece.X ? state.XPiecesCount : state.OPiecesCount);

    private static int DimX(GameState state) => state.GameBoard.Length;
    private static int DimY(GameState state) => state.GameBoard[0].Length;

    private static bool IsOnBoard(GameState state, int x, int y) =>
        x >= 0 && x < DimX(state) && y >= 0 && y < DimY(state);

    private static bool GridFits(GameState state, int x, int y)
    {
        var gridSize = state.GameConfiguration.GridSizeAndWinCondition;
        return x >= 0 && y >= 0 && x + gridSize <= DimX(state) && y + gridSize <= DimY(state);
    }

    private static IEnumerable<Point> Cells(GameState state)
    {
        for (var x = 0; x < DimX(state); x++)
        {
            for (var y = 0; y < DimY(state); y++)
            {
                yield return new Point(x, y);
            }
        }
    }

    private static void PlaceGrid(GameState state, int x, int y)
    {
        var gridSize = state.GameConfiguration.GridSizeAndWinCondition;
        for (var i = 0; i < DimX(state); i++)
        {
            for (var j = 0; j < DimY(state); j++)
            {
                var inside = i >= x && i < x + gridSize && j >= y && j < y + gridSize;
                state.GameGrid[i][j] = inside ? EGameGrid.Grid : EGameGrid.Empty;
            }
        }
    }
}
