using System.Drawing;
using GameBrain;
using MenuSystem;


namespace ConsoleApp;

public static class GameController
{
    private static readonly GameEngine Engine = new();
    private static readonly AiBrain Ai = new(Engine, new AiStrategyFactory(Engine));

    public static string StartNewGameLoop()
    {
        EGameMode gameMode = ChooseGameMode();
        GetPlayerNames(gameMode, out string playerA, out string playerB);
        EAiDifficulty? playerXDifficulty = gameMode == EGameMode.AiVsAi ? ChooseDifficulty("X") : null;
        EAiDifficulty? playerODifficulty = gameMode is EGameMode.PlayerVsAi or EGameMode.AiVsAi
            ? ChooseDifficulty("O")
            : null;
        
        // The console has no persistence, so it only plays the built-in Classical rules (the GameConfig defaults).
        var gameState = Engine.CreateInitialState(new GameConfig { Name = "Classical" });
        gameState.PlayerXDifficulty = playerXDifficulty;
        gameState.PlayerODifficulty = playerODifficulty;
        var gameInstance = new GameSession(gameState, gameMode, playerA, playerB);
        
        return GameplayLoop(gameInstance, string.Empty);
    }
    
    private static string GameplayLoop(GameSession gameInstance, string message)
    {
        ConsoleUI.Visualizer.DrawBoard(gameInstance.State);
        WriteMessages(message, "SPECIAL");
        WriteMessages(gameInstance.State.NextMoveBy == EGamePiece.X
            ? $"X's turn ({PlayerLabel(gameInstance.PlayerAName, gameInstance.State.PlayerXDifficulty)})"
            : $"O's turn ({PlayerLabel(gameInstance.PlayerBName, gameInstance.State.PlayerODifficulty)})", "TURN");
        CheckForWin(gameInstance);
        
        if ((gameInstance.GameMode == EGameMode.PlayerVsAi && gameInstance.State.NextMoveBy == EGamePiece.O) ||
            gameInstance.GameMode == EGameMode.AiVsAi)
        {
            Thread.Sleep(2 * 1000);
            AiMove(gameInstance);
        }
        else
        {
            ShowMenu(gameInstance);
        }

        return string.Empty;
    }

    private static EGameMode ChooseGameMode()
    {
        EGameMode chosenGameMode = 0;
        var gameModeMenu = new Menu(EMenuLevel.Main,
            "Choose your game mode", [

                new MenuItem()
                {
                    Title = "Player versus Computer",
                    MenuItemAction = () =>
                    {
                        chosenGameMode = EGameMode.PlayerVsAi;
                        return string.Empty;
                    },
                    Shortcut = "C"
                },

                new MenuItem()
                {
                    Title = "Player versus Player",
                    MenuItemAction = () =>
                    {
                        chosenGameMode = EGameMode.PlayerVsPlayer;
                        return string.Empty;
                    },
                    Shortcut = "P"
                },

                new MenuItem()
                {
                    Title = "Computer versus Computer",
                    MenuItemAction = () =>
                    {
                        chosenGameMode = EGameMode.AiVsAi;
                        return string.Empty;
                    },
                    Shortcut = "A"
                }
            ], listMenuFlag: true);
        gameModeMenu.Run();
        
        return chosenGameMode;
    }
    

    private static EAiDifficulty ChooseDifficulty(string computerPlayer)
    {
        var chosenDifficulty = EAiDifficulty.Easy;
        var difficultyMenu = new Menu(EMenuLevel.Main,
            $"Choose difficulty for computer player {computerPlayer}", [
                new MenuItem()
                {
                    Title = "Easy",
                    MenuItemAction = () =>
                    {
                        chosenDifficulty = EAiDifficulty.Easy;
                        return string.Empty;
                    },
                    Shortcut = "1"
                },
                new MenuItem()
                {
                    Title = "Hard",
                    MenuItemAction = () =>
                    {
                        chosenDifficulty = EAiDifficulty.Hard;
                        return string.Empty;
                    },
                    Shortcut = "2"
                }
            ], listMenuFlag: true);
        difficultyMenu.Run();

        return chosenDifficulty;
    }

    private static string PlayerLabel(string playerName, EAiDifficulty? difficulty) =>
        difficulty == null ? playerName : $"{playerName} · Computer · {difficulty}";

    private static Point AskCoordinates()
    {
        Point output;
        string input;
        do
        {
            WriteMessages("Enter coordinates <x,y>: ", "ACTION");
            input = Console.ReadLine()!;
            if (!ValidateCoordinates(input, out output))
            {
                Console.WriteLine("Invalid coordinates");
            }
        } while (!ValidateCoordinates(input, out output));
        
        return output;
    }

    private static void MakeMove(GameSession gameInstance)
    {
        var coords = AskCoordinates();
        
        if (!TryApply(gameInstance, new GameMove.Place(coords.X, coords.Y)))
        {
            GameplayLoop(gameInstance, "Invalid coordinates");
        }
        
        GameplayLoop(gameInstance, string.Empty);
    }

    private static void MoveGrid(GameSession gameInstance)
    {
        Point coordinates = AskCoordinates();

        if (!TryApply(gameInstance, new GameMove.MoveGrid(coordinates.X, coordinates.Y)))
        {
            GameplayLoop(gameInstance, "Invalid coordinates!");
        }
        
        GameplayLoop(gameInstance, string.Empty);
    }

    private static void MoveExistingPiece(GameSession gameInstance)
    {
        Console.WriteLine("Coordinates of button You want to move:");
        Point previousCoords = AskCoordinates();
        Console.WriteLine("Where do You want to move it?");
        Point coordinates = AskCoordinates();
        
        if (!TryApply(gameInstance,
                new GameMove.Relocate(previousCoords.X, previousCoords.Y, coordinates.X, coordinates.Y)))
        {
            GameplayLoop(gameInstance, "Invalid coordinates");
        }
        
        GameplayLoop(gameInstance, string.Empty);
    }

    private static bool TryApply(GameSession gameInstance, GameMove move)
    {
        var result = Engine.Apply(gameInstance.State, move);
        if (result.IsSuccess)
        {
            gameInstance.State = result.State;
        }

        return result.IsSuccess;
    }

    private static void ResetTheGame(GameSession gameInstance)
    {
        gameInstance.State = Engine.Reset(gameInstance.State);
        GameplayLoop(gameInstance, string.Empty);
    }
    private static void ShowMenu(GameSession gameInstance)
    {
        List<MenuItem> actions = new List<MenuItem>();
        
        actions.Add(new MenuItem()
        {
            Shortcut = "B",
            Title = "Place a button",
            MenuItemAction = () =>
            {
                MakeMove(gameInstance);
                return string.Empty;
            },
        });
        actions.Add(new MenuItem()
        {
            Shortcut = "R",
            Title = "Reset the game",
            MenuItemAction = () =>
            {
                ResetTheGame(gameInstance);
                return string.Empty;
            }
        });

        if (Engine.GetAllowedActions(gameInstance.State).TurnsUntilUnlock == 0)
        {
            actions.Add(new MenuItem()
            {
                Shortcut = "E",
                Title = "Move existing piece",
                MenuItemAction = () =>
                {
                    MoveExistingPiece(gameInstance);
                    return String.Empty;
                },
            });

            actions.Add(new MenuItem()
            {
                Shortcut = "G",
                Title = "Move the grid",
                MenuItemAction = () =>
                {
                    MoveGrid(gameInstance);
                    return string.Empty;
                }
            });
        }
            
        Menu actionMenu = new Menu(
            EMenuLevel.Main, "Choose your action:", actions, listMenuFlag: true);
        actionMenu.Run();
    }
    
    private static bool ValidateCoordinates(string input, out Point coordinates)
    {
        coordinates = new Point();
        if (input.Length != 3 || !input.Contains(','))
        {
            return false;
        }
        var inputSplit = input.Split(",");
        if (int.TryParse(inputSplit[0].Trim(), out int x) &&
            int.TryParse(inputSplit[1].Trim(), out int y))
        {
            coordinates = new Point(x, y);
            return true;
        }

        return false;
    }
    
    private static void CheckForWin(GameSession gameInstance)
    {
        switch (Engine.GetStatus(gameInstance.State))
        {
            case EGameStatus.XWins:
                HandleGameEnd("X won the game! Congrats!");
                break;
            case EGameStatus.OWins:
                HandleGameEnd("O won the game! Congrats!");
                break;
            case EGameStatus.Tie:
                HandleGameEnd("It's a tie! Maybe a new game will sort it out!");
                break;
            case EGameStatus.UnFinished:
                break;
        }
    }
    
    private static void HandleGameEnd(string message)
    {
        WriteMessages(message, "SPECIAL");
        Console.WriteLine("Press any key to return to the main menu...");
        Console.ReadKey(true);
        Console.Clear();
        Menus.MainMenu.Run();
    }

    private static void WriteMessages(string message, string messageFlag)
    {
        switch (messageFlag)
        {
            case "SPECIAL":
                Console.ForegroundColor = ConsoleColor.Yellow;
                break;
            case "ACTION":
                Console.ForegroundColor = ConsoleColor.DarkGreen;
                break;
            case "TURN" :
                Console.ForegroundColor = ConsoleColor.Blue;
                break;
        }
        Console.WriteLine(message);
        Console.ResetColor();
    }

    private static void GetPlayerNames(EGameMode gameMode, out string playerA, out string playerB)
    {
        playerA = playerB = "";
        switch (gameMode)
        {
            case EGameMode.PlayerVsAi:
                playerA = AskForPlayerName("Player A");
                playerB = "AI";
                break;
            case EGameMode.PlayerVsPlayer:
                playerA = AskForPlayerName("Player A");
                playerB = AskForPlayerName("Player B");
                break;
            case EGameMode.AiVsAi:
                playerA = "AI";
                playerB = "AI";
                break;
        }
    }

    private static string AskForPlayerName(string player)
    {
        string playerName;
        do
        {
            WriteMessages($"Please enter {player}'s name: ", "ACTION");
            playerName = Console.ReadLine()!;
        } while (playerName == string.Empty);
        
        playerName = playerName.Trim();
        
        return playerName;
    }

    private static void AiMove(GameSession gameInstance)
    {
        gameInstance.State = Ai.AiMove(gameInstance.State);
        GameplayLoop(gameInstance, string.Empty);
    }
    
}