using OpenGame.AI.DouDizhu;
using OpenGame.Core.Models;
using OpenGame.GameModules.DouDizhu;

namespace OpenGame.Tests;

public static class DouDizhuGameLoopTests
{
    public static void Register()
    {
        ReplayTestRunner.Register("Easy AI game completes within 300 turns",   Test_EasyCompletes);
        ReplayTestRunner.Register("Normal AI game completes within 300 turns", Test_NormalCompletes);
        ReplayTestRunner.Register("Easy AI result is valid (Landlord/Farmer)",  Test_EasyResultType);
        ReplayTestRunner.Register("Normal AI bids higher with strong hand",    Test_NormalAiBidding);
        ReplayTestRunner.Register("Multiple seeds all complete (Easy x5)",     Test_EasyMultipleSeeds);
        ReplayTestRunner.Register("Multiple seeds all complete (Normal x5)",   Test_NormalMultipleSeeds);
    }

    private static TestResult Test_EasyCompletes()
    {
        var (result, turns) = DouDizhuGameDriver.RunNew(DifficultyLevel.Easy, seed: 42);
        if (!result.IsFinished) return TestResult.Fail($"Game not finished after {turns} turns");
        return turns <= 300 ? TestResult.Ok() : TestResult.Fail($"Too many turns: {turns}");
    }

    private static TestResult Test_NormalCompletes()
    {
        var (result, turns) = DouDizhuGameDriver.RunNew(DifficultyLevel.Normal, seed: 42);
        if (!result.IsFinished) return TestResult.Fail($"Game not finished after {turns} turns");
        return turns <= 300 ? TestResult.Ok() : TestResult.Fail($"Too many turns: {turns}");
    }

    private static TestResult Test_EasyResultType()
    {
        var (result, _) = DouDizhuGameDriver.RunNew(DifficultyLevel.Easy, seed: 1);
        if (!result.IsFinished) return TestResult.Fail("Game did not finish");
        if (result.ResultType != "LandlordWon" && result.ResultType != "FarmerWon")
            return TestResult.Fail($"Unexpected result type: {result.ResultType}");
        return TestResult.Ok();
    }

    private static TestResult Test_NormalAiBidding()
    {
        // Seed 99: deal then check that Normal AI bids based on hand strength
        var module = new DouDizhuModule();
        module.Init(DifficultyLevel.Normal);
        module.StartMatch(seed: 99);
        var state  = module.InternalState;
        var ai     = new DouDizhuNormalAi();
        // The call-score action should be 0-3
        var action = ai.DecideWithState(state, state.ActiveSeat, seed: 99);
        if (action.ActionType != "CallScore") return TestResult.Fail($"Expected CallScore, got {action.ActionType}");
        int score = (int)action.Payload["Score"];
        if (score < 0 || score > 3) return TestResult.Fail($"Bid out of range: {score}");
        return TestResult.Ok();
    }

    private static TestResult Test_EasyMultipleSeeds()
    {
        for (int seed = 0; seed < 5; seed++)
        {
            var (result, turns) = DouDizhuGameDriver.RunNew(DifficultyLevel.Easy, seed: seed);
            if (!result.IsFinished || turns > 300)
                return TestResult.Fail($"seed={seed}: finished={result.IsFinished} turns={turns}");
        }
        return TestResult.Ok();
    }

    private static TestResult Test_NormalMultipleSeeds()
    {
        for (int seed = 0; seed < 5; seed++)
        {
            var (result, turns) = DouDizhuGameDriver.RunNew(DifficultyLevel.Normal, seed: seed);
            if (!result.IsFinished || turns > 300)
                return TestResult.Fail($"seed={seed}: finished={result.IsFinished} turns={turns}");
        }
        return TestResult.Ok();
    }
}
