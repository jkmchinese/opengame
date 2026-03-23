using System;
using System.Collections.Generic;
using OpenGame.AI.DouDizhu;
using OpenGame.Core.Models;
using OpenGame.Core.State;
using OpenGame.GameModules.DouDizhu;
using OpenGame.GameModules.ShengJi;
using OpenGame.GameModules.XiangQi;
using OpenGame.Lobby;

namespace OpenGame.Tests;

public static class Week4RegressionTests
{
    public static void Register()
    {
        ReplayTestRunner.Register("Difficulty profile scales by level",        Test_DifficultyProfile);
        ReplayTestRunner.Register("DouDizhu Hard AI completes within 300",     Test_DouDizhuHardCompletes);
        ReplayTestRunner.Register("Hard bidding >= Normal on average",         Test_HardBidAverageVsNormal);
        ReplayTestRunner.Register("DouDizhu all difficulties multi-seed",      Test_DouDizhuMatrix);
        ReplayTestRunner.Register("Lobby enter/exit 20 cycles stable",         Test_LobbyEnterExitStability);
        ReplayTestRunner.Register("ShengJi full round multi-seed",             Test_ShengJiMultiSeed);
        ReplayTestRunner.Register("XiangQi random legal move stress",          Test_XiangQiStress);
    }

    private static TestResult Test_DifficultyProfile()
    {
        var easy   = DifficultyProfile.For(DifficultyLevel.Easy);
        var normal = DifficultyProfile.For(DifficultyLevel.Normal);
        var hard   = DifficultyProfile.For(DifficultyLevel.Hard);

        if (!(easy.ThinkDelayMs > normal.ThinkDelayMs && normal.ThinkDelayMs > hard.ThinkDelayMs))
            return TestResult.Fail("ThinkDelayMs should decrease Easy > Normal > Hard");
        if (!(easy.MistakeRate > normal.MistakeRate && normal.MistakeRate > hard.MistakeRate))
            return TestResult.Fail("MistakeRate should decrease Easy > Normal > Hard");
        if (!(easy.SearchDepth < normal.SearchDepth && normal.SearchDepth < hard.SearchDepth))
            return TestResult.Fail("SearchDepth should increase Easy < Normal < Hard");
        return TestResult.Ok();
    }

    private static TestResult Test_DouDizhuHardCompletes()
    {
        var (result, turns) = DouDizhuGameDriver.RunNew(DifficultyLevel.Hard, seed: 7);
        if (!result.IsFinished) return TestResult.Fail($"Hard game not finished in {turns} turns");
        return turns <= 300 ? TestResult.Ok() : TestResult.Fail($"Hard turns too many: {turns}");
    }

    private static TestResult Test_HardBidAverageVsNormal()
    {
        int hardSum = 0;
        int normalSum = 0;
        int hardStrictHigher = 0;

        var hardAi = new DouDizhuHardAi();
        var normAi = new DouDizhuNormalAi();

        for (int seed = 0; seed < 20; seed++)
        {
            var module = new DouDizhuModule();
            module.Init(DifficultyLevel.Hard);
            module.StartMatch(seed);

            var state = module.InternalState;
            int seat  = state.ActiveSeat;

            var hardAction = hardAi.DecideWithState(state, seat, seed);
            var normAction = normAi.DecideWithState(state, seat, seed);

            int hb = (int)hardAction.Payload["Score"];
            int nb = (int)normAction.Payload["Score"];
            hardSum += hb;
            normalSum += nb;
            if (hb > nb) hardStrictHigher++;
        }

        if (hardSum < normalSum)
            return TestResult.Fail($"Hard total bid {hardSum} < Normal {normalSum}");
        if (hardStrictHigher == 0)
            return TestResult.Fail("Hard never bids above Normal in 20 seeds");
        return TestResult.Ok();
    }

    private static TestResult Test_DouDizhuMatrix()
    {
        foreach (var d in new[] { DifficultyLevel.Easy, DifficultyLevel.Normal, DifficultyLevel.Hard })
        {
            for (int seed = 0; seed < 5; seed++)
            {
                var (result, turns) = DouDizhuGameDriver.RunNew(d, seed);
                if (!result.IsFinished || turns > 300)
                    return TestResult.Fail($"{d} seed={seed}: finished={result.IsFinished} turns={turns}");
            }
        }
        return TestResult.Ok();
    }

    private static TestResult Test_LobbyEnterExitStability()
    {
        var fsm = new GameStateMachine();
        var nav = new LobbyNavigationService(fsm);

        for (int i = 0; i < 20; i++)
        {
            var modules = new[]
            {
                (object)new DouDizhuModule(),
                new XiangQiModule(),
                new ShengJiModule()
            };

            foreach (var obj in modules)
            {
                var mod = (OpenGame.Core.Interfaces.IGameModule)obj;
                bool entered = nav.EnterGame(mod, DifficultyLevel.Normal, seed: i + 100);
                if (!entered) return TestResult.Fail($"Cycle {i}: EnterGame failed for {mod.GameType}");
                bool exited = nav.ExitToLobby();
                if (!exited) return TestResult.Fail($"Cycle {i}: ExitToLobby failed for {mod.GameType}");
            }
        }

        return TestResult.Ok();
    }

    private static TestResult Test_ShengJiMultiSeed()
    {
        for (int seed = 0; seed < 3; seed++)
        {
            var tr = ShengJiTests.RunFullRound(seed + 31);
            if (!tr.Passed) return TestResult.Fail($"ShengJi full-round failed on seed={seed + 31}: {tr.FailureMessage}");
        }
        return TestResult.Ok();
    }

    private static TestResult Test_XiangQiStress()
    {
        var mod = new XiangQiModule();
        mod.Init(DifficultyLevel.Normal);
        mod.StartMatch(seed: 1);

        var rng = new Random(1234);
        int played = 0;

        for (int i = 0; i < 80; i++)
        {
            var st = mod.InternalState;
            if (st.IsFinished) break;

            var legal = MoveGenerator.GetLegalMoves(st.Board, st.ActiveColor);
            if (legal.Count == 0) break;

            var mv = legal[rng.Next(legal.Count)];
            bool ok = mod.ApplyAction(new GameAction
            {
                ActionType = "Move",
                ActorSeat = st.ActiveColor == PieceColor.Red ? 0 : 1,
                Payload = new Dictionary<string, object>
                {
                    ["FromCol"] = mv.FromCol,
                    ["FromRow"] = mv.FromRow,
                    ["ToCol"] = mv.ToCol,
                    ["ToRow"] = mv.ToRow
                }
            });

            if (!ok) return TestResult.Fail($"Move rejected at step {i}");
            played++;
        }

        if (!mod.InternalState.IsFinished)
        {
            bool surrendered = mod.ApplyAction(new GameAction
            {
                ActionType = "Surrender",
                ActorSeat = mod.InternalState.ActiveColor == PieceColor.Red ? 0 : 1
            });
            if (!surrendered) return TestResult.Fail("Surrender failed after stress play");
        }

        if (played < 20)
            return TestResult.Fail($"Too few legal moves played in stress test: {played}");

        return TestResult.Ok();
    }
}
