using System.Drawing;
using Domain;

namespace GameBrain;

public class GameWinChecker
{
    public static void CheckForWin(Point gridCoordinates, GameState gameState)
    {
        gameState.CurrentStatus = GetStatus(gameState.GameBoard, gridCoordinates,
            gameState.GameConfiguration.GridSizeAndWinCondition, gameState.CurrentStatus);
    }

    public static EGameStatus GetStatus(EGamePiece[][] board, Point gridCoordinates, int winCondition,
        EGameStatus status = EGameStatus.UnFinished)
     {
         status = CheckRows(gridCoordinates.X, gridCoordinates.Y, board, winCondition, status);
         if (status is EGameStatus.Tie or EGameStatus.OWins or EGameStatus.XWins)
         {
             return status;
         }

         status = CheckColumns(gridCoordinates.X, gridCoordinates.Y, board, winCondition, status);
         if (status is EGameStatus.Tie or EGameStatus.OWins or EGameStatus.XWins)
         {
             return status;
         }

         return CheckDiagonals(gridCoordinates.X, gridCoordinates.Y, board, winCondition, status);
     }
     private static EGameStatus CheckRows(int x, int y, EGamePiece[][] board, int winCon, EGameStatus status)
     {
         for (var z = 0; z < winCon; z++)
         {
             var xCount = 0;
             var oCount = 0;
             for (var q = 0; q < winCon; q++)
             {
                 switch (board[x + q][y + z])
                 {
                     case EGamePiece.O:
                         oCount++;
                         break;
                     case EGamePiece.X:
                         xCount++;
                         break;
                     case EGamePiece.Empty:
                         break;
                 }

                 status = IfWall(xCount, oCount, status, winCon);
             }
         }

         return status;
     }

     private static EGameStatus CheckColumns(int x, int y, EGamePiece[][] board, int winCon, EGameStatus status)
     {
         for (var z = 0; z < winCon; z++)
         {
             var xCount = 0;
             var oCount = 0;
             for (var q = 0; q < winCon; q++)
             {
                 switch (board[x + z][y + q])
                 {
                     case EGamePiece.O:
                         oCount++;
                         break;
                     case EGamePiece.X:
                         xCount++;
                         break;
                     case EGamePiece.Empty:
                         break;
                 }

                 status = IfWall(xCount, oCount, status, winCon);
             }
         }

         return status;
     }

     private static EGameStatus CheckDiagonals(int x, int y, EGamePiece[][] board, int winCon, EGameStatus status)
     {
         status = Diag1(x, y, board, winCon, status);

         return Diag2(x, y, board, winCon, status);
     }

     private static EGameStatus Diag1(int x, int y, EGamePiece[][] board, int winCon, EGameStatus status)
     {
         var oCount = 0;
         var xCount = 0;
         for (var i = 0; i < winCon; i++)
         {
             switch (board[x + i][y + i])
             {
                 case EGamePiece.O:
                     oCount++;
                     break;
                 case EGamePiece.X:
                     xCount++;
                     break;
                 case EGamePiece.Empty:
                     break;
             }

             if (xCount == winCon)
             {
                 status = EGameStatus.XWins;
             }
             else if (oCount == winCon)
             {
                 status = EGameStatus.OWins;
             }
         }

         return status;
     }

     private static EGameStatus Diag2(int x, int y, EGamePiece[][] board, int winCon, EGameStatus status)
     {
         var oCount = 0;
         var xCount = 0;
         var i = 0;
         for (var j = winCon - 1; j >= 0; j--)
         {
             switch (board[x + j][y + i])
             {
                 case EGamePiece.O:
                     oCount++;
                     break;
                 case EGamePiece.X:
                     xCount++;
                     break;
                 case EGamePiece.Empty:
                     break;
             }

             if (xCount == winCon)
             {
                 status = EGameStatus.XWins;
             }
             else if (oCount == winCon)
             {
                 status = EGameStatus.OWins;
             }

             i++;
         }

         return status;
     }

     private static EGameStatus IfWall(int xCount, int oCount, EGameStatus status, int winCon)
     {
         if (xCount == winCon && status != EGameStatus.OWins)
         {
             return EGameStatus.XWins;
         }

         if (oCount == winCon && status != EGameStatus.XWins)
         {
             return EGameStatus.OWins;
         }

         if (xCount == winCon && status == EGameStatus.OWins)
         {
             return EGameStatus.Tie;
         }

         if (oCount == winCon && status == EGameStatus.XWins)
         {
             return EGameStatus.Tie;
         }

         return status;
     }
}
