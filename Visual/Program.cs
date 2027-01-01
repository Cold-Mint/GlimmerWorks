namespace GlimmerWorks.Visual;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        var gameContext = new GameContext();
        using var game = new Game(gameContext);
        game.Run();
    }
}