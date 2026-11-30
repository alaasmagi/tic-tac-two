using Domain;
using GameBrain;
using Xunit.Abstractions;

namespace Tests;

public class AiSimulationTests(ITestOutputHelper output)
{
    private const int Games = 50;
    private const int MoveCap = 200;

    [Fact]
    public void Hard_BeatsEasy_AtLeast80Percent()
    {
        var engine = new GameEngine();
        var classical = new GameConfig { Name = "Classical" };
        var results = new EGameStatus[Games];
        var hardPieces = new EGamePiece[Games];

        // X always moves first, so alternating Hard between X and O alternates who starts.
        Parallel.For(0, Games, new ParallelOptions { MaxDegreeOfParallelism = 4 }, game =>
        {
            var hardPiece = game % 2 == 0 ? EGamePiece.X : EGamePiece.O;
            var hard = new MinimaxAiStrategy(engine, random: new Random(game));
            var easy = new RandomAiStrategy(engine, new Random(1000 + game));

            var state = engine.CreateInitialState(classical);
            for (var move = 0; move < MoveCap && engine.GetStatus(state) == EGameStatus.UnFinished; move++)
            {
                var strategy = state.NextMoveBy == hardPiece ? (IAiStrategy)hard : easy;
                state = engine.Apply(state, strategy.ChooseMove(state, state.NextMoveBy)).State!;
            }

            hardPieces[game] = hardPiece;
            results[game] = engine.GetStatus(state);
        });

        var hardWins = results.Where((status, i) => Winner(status) == hardPieces[i]).Count();
        var easyWins = results.Where((status, i) =>
            Winner(status) != EGamePiece.Empty && Winner(status) != hardPieces[i]).Count();
        var capped = results.Count(s => s == EGameStatus.UnFinished);
        var ties = results.Count(s => s == EGameStatus.Tie);
        output.WriteLine($"Hard wins {hardWins}/{Games}, Easy wins {easyWins}, ties {ties}, capped (draw) {capped}");

        Assert.True(hardWins >= Games * 0.8, $"Hard won only {hardWins}/{Games}");
    }

    private static EGamePiece Winner(EGameStatus status) => status switch
    {
        EGameStatus.XWins => EGamePiece.X,
        EGameStatus.OWins => EGamePiece.O,
        _ => EGamePiece.Empty
    };
}
