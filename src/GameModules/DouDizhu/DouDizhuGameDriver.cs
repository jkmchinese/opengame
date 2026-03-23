using System.Collections.Generic;
using OpenGame.Core.Models;
using OpenGame.GameModules.DouDizhu;

namespace OpenGame.AI.DouDizhu;

public static class DouDizhuGameDriver
{
    /// <summary>Run a game to completion using per-seat AI instances.</summary>
    internal static (GameResult result, int turns) Run(
        DouDizhuModule module,
        IDouDizhuAi[] ais,
        int seed     = 0,
        int maxTurns = 500)
    {
        for (int turn = 0; turn < maxTurns; turn++)
        {
            var state = module.InternalState;
            if (state.Phase == DouDizhuPhase.Finished)
                return (module.JudgeResult(), turn);

            int seat   = state.ActiveSeat;
            var action = ais[seat].DecideWithState(state, seat, seed ^ (turn * 997 + seat));
            module.ApplyAction(action);
        }
        return (new GameResult { IsFinished = false, ResultType = "MaxTurnsExceeded" }, maxTurns);
    }

    /// <summary>Convenience: start a new match and run all 3 seats with the same difficulty.</summary>
    public static (GameResult result, int turns) RunNew(
        DifficultyLevel difficulty, int seed = 0, int maxTurns = 500)
    {
        var module = new DouDizhuModule();
        module.Init(difficulty);
        module.StartMatch(seed);
        var ai = CreateAi(difficulty);
        return Run(module, new[] { ai, ai, ai }, seed, maxTurns);
    }

    private static IDouDizhuAi CreateAi(DifficultyLevel difficulty) => difficulty switch
    {
        DifficultyLevel.Normal => new DouDizhuNormalAi(),
        DifficultyLevel.Hard   => new DouDizhuNormalAi(), // placeholder until Hard AI
        _                      => new DouDizhuEasyAi()
    };
}
