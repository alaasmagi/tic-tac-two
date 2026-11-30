using System.Drawing;
using DAL;
using Domain;
using GameBrain;
using MenuSystem;


namespace ConsoleApp;

public static class GameController
{
    private static IConfigRepository _configRepository = default!;
    private static IGameRepository _gameRepository = default!;
    private static readonly GameEngine Engine = new();
    private static readonly AiBrain Ai = new(Engine, new AiStrategyFactory(Engine));

    public static string StartNewGameLoop(IConfigRepository configRepository, IGameRepository gameRepository)
    {
        _configRepository = configRepository;
        _gameRepository = gameRepository;

        EGameMode gameMode = ChooseGameMode();
        GetPlayerNames(gameMode, out string playerA, out string playerB);
        EAiDifficulty? playerXDifficulty = gameMode == EGameMode.AiVsAi ? ChooseDifficulty("X") : null;
        EAiDifficulty? playerODifficulty = gameMode is EGameMode.PlayerVsAi or EGameMode.AiVsAi
            ? ChooseDifficulty("O")
            : null;
        
        var chosenConfigShortcut = ChooseConfiguration();

        if (!int.TryParse(chosenConfigShortcut, out var configNo))
        {
            return chosenConfigShortcut;
        }
        
        var chosenConfig = _configRepository.GetConfigurationByName(
            _configRepository.GetConfigurationNames()[configNo]
        );
        
        var gameState = Engine.CreateInitialState(chosenConfig);
        gameState.PlayerXDifficulty = playerXDifficulty;
        gameState.PlayerODifficulty = playerODifficulty;
        var gameInstance = new GameSession(gameState, gameMode, playerA, playerB, string.Empty);
        
        return GameplayLoop(gameInstance, string.Empty);
    }
    
    public static string LoadExistingGameLoop(IConfigRepository configRepository, IGameRepository gameRepository)
    {
        _configRepository = configRepository;
        _gameRepository = gameRepository;

        string playerName = AskForPlayerName("one of the player");
        var chosenSaveGameShortcut = ChooseSaveGame(playerName);
        
        int saveGameOption = int.Parse(chosenSaveGameShortcut);
        if (saveGameOption == -1)
        {
            return "";
        }
        
        _gameRepository.LoadGame(_gameRepository.GetSaveGameNames(playerName)[saveGameOption], 
            out GameState chosenSaveGame, out string playerA, out string playerB, out EGameMode gameMode);
        var gameInstance = new GameSession(chosenSaveGame, gameMode, playerA, playerB,
            _gameRepository.GetSaveGameNames(playerName)[saveGameOption]);
        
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

    private static string ChooseConfiguration()
    {
        var configMenuItems = new List<MenuItem>();

        for (var i = 0; i < _configRepository.GetConfigurationNames().Count; i++)
        {
            var returnValue = i.ToString();
            configMenuItems.Add(new MenuItem()
            {
                Title = _configRepository.GetConfigurationNames()[i],
                Shortcut = (i + 1).ToString(),
                MenuItemAction = () => returnValue
            });
        }

        var configMenu = new Menu(EMenuLevel.Secondary,
            "Choose game config",
            configMenuItems, listMenuFlag: true);

        return  configMenu.Run();
    }
    
    private static string ChooseSaveGame(string playerName)
    {

        if (_gameRepository.GetSaveGameNames(playerName).Count == 0)
        {
            Console.WriteLine("No saved games found");
            return "-1";
        }
        
        var saveGameMenuItems = new List<MenuItem>();

        for (var i = 0; i < _gameRepository.GetSaveGameNames(playerName).Count; i++)
        {
            var returnValue = i.ToString();
            saveGameMenuItems.Add(new MenuItem()
            {
                Title = _gameRepository.GetSaveGameNames(playerName)[i],
                Shortcut = (i + 1).ToString(),
                MenuItemAction = () => returnValue
            });
        }

        var saveGameMenu = new Menu(EMenuLevel.Secondary,
            "Choose your savegame",
            saveGameMenuItems, listMenuFlag: true);

        return  saveGameMenu.Run();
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
            Shortcut = "S",
            Title = "Save the current game and exit",
            MenuItemAction = () =>
            {
                _gameRepository.SaveGame(
                    gameInstance.SaveGameName,
                    gameInstance.State.ToJsonString(),
                    gameInstance.State.GameConfiguration.Name,
                    gameInstance.PlayerAName,
                    gameInstance.PlayerBName,
                    gameInstance.GameMode
                );
                return string.Empty;
            }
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
                _gameRepository.DeleteGame(gameInstance.SaveGameName);
                break;
            case EGameStatus.OWins:
                HandleGameEnd("O won the game! Congrats!");
                _gameRepository.DeleteGame(gameInstance.SaveGameName);
                break;
            case EGameStatus.Tie:
                HandleGameEnd("It's a tie! Maybe a new game will sort it out!");
                _gameRepository.DeleteGame(gameInstance.SaveGameName);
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