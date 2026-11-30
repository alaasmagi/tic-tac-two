using MenuSystem;

namespace ConsoleApp;

public static class Menus
{
    public static readonly Menu MainMenu = new Menu(
        EMenuLevel.Main,
        "TIC-TAC-TWO", [
            
            new MenuItem()
            {
                Shortcut = "N",
                Title = "New game",
                MenuItemAction = GameController.StartNewGameLoop
            }
        ], listMenuFlag: false);
}