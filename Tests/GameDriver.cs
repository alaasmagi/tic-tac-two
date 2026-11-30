using System.Drawing;
using Domain;
using GameBrain;

namespace Tests;

/// <summary>Plays a game through the rules the way ConsoleApp, WebApp and AiBrain apply them.</summary>
public class GameDriver
{
    private readonly GameEngine _engine = new();
    private GameState _state;

    public GameDriver(GameConfig config)
    {
        _state = _engine.CreateInitialState(config);
    }

    public EGamePiece NextMoveBy => _state.NextMoveBy;
    public EGameStatus Status => _engine.GetStatus(_state);
    public int XPieces => _state.XPiecesCount;
    public int OPieces => _state.OPiecesCount;
    public Point GridPosition => _engine.GetGridPosition(_state);

    public EGamePiece PieceAt(int x, int y) => _state.GameBoard[x][y];

    public bool Place(int x, int y) => Apply(new GameMove.Place(x, y));

    public bool MoveGrid(int x, int y) => Apply(new GameMove.MoveGrid(x, y));

    public bool Relocate(int fromX, int fromY, int toX, int toY) =>
        Apply(new GameMove.Relocate(fromX, fromY, toX, toY));

    public void Reset() => _state = _engine.Reset(_state);

    private bool Apply(GameMove move)
    {
        var result = _engine.Apply(_state, move);
        if (result.IsSuccess)
        {
            _state = result.State;
        }

        return result.IsSuccess;
    }
}
