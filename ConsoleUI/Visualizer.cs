using GameBrain;

namespace ConsoleUI;

public static class Visualizer
{
    public static void DrawBoard(GameState gameState)
    {
        var dimX = gameState.GameBoard.Length;
        var dimY = gameState.GameBoard[0].Length;
        Console.Clear();
        Console.Write("y\\x");
        for (var x = 0; x < dimX; x++)
        {
            Console.Write($" {x}  ");
        }
        Console.WriteLine("");

        
        for (var y = 0; y < dimY; y++)
        {
            Console.Write($"{y}  ");
            for (var x = 0; x < dimX; x++)
            {
                Console.Write(" " + DrawGamePiece(gameState.GameBoard[x][y]) + " ");
                if (x == dimX - 1) continue;
                if (gameState.GameGrid[x][y] == EGameGrid.Grid && gameState.GameGrid[x + 1][y] == EGameGrid.Grid){
                    Console.ForegroundColor = ConsoleColor.Cyan;
                    Console.Write("|");
                    Console.ResetColor();
                }
                else {
                    Console.Write("|");
                }
                
            }

            Console.WriteLine();
            if (y == dimY - 1) continue;
            Console.Write("   ");
            for (var x = 0; x < dimX; x++)
            {
                if (gameState.GameGrid[x][y] == EGameGrid.Grid && gameState.GameGrid[x][y + 1] == EGameGrid.Grid){
                    Console.ForegroundColor = ConsoleColor.Cyan;
                    Console.Write("---");
                    Console.ResetColor();
                    
                    if (x != dimX - 1 && gameState.GameGrid[x + 1][y + 1] == EGameGrid.Grid)
                    {
                        Console.ForegroundColor = ConsoleColor.Cyan;
                        Console.Write("+");
                        Console.ResetColor();
                    }
                    else if (x != dimX - 1)
                    {
                        Console.Write("+");
                    }
                }
                else
                {
                    Console.Write("---");
                    if (x != dimX - 1)
                    {
                        Console.Write("+");
                    }
                }
            }
            Console.WriteLine();
        }
    }
    
    private static string DrawGamePiece(EGamePiece piece) =>
        piece switch
        {
            EGamePiece.O => "O",
            EGamePiece.X => "X",
            _ => " "
        };
}