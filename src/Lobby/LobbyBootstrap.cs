using System.Collections.Generic;
using OpenGame.Core.Models;
using OpenGame.Core.State;
using OpenGame.GameModules.DouDizhu;
using OpenGame.GameModules.XiangQi;
using OpenGame.GameModules.ShengJi;
using OpenGame.Lobby;
using OpenGame.Tests;

/// <summary>
/// Lobby bootstrap entry point.
/// In Unity: attach LobbyBootstrap as a MonoBehaviour and call Bootstrap() from Awake.
/// In standalone tests: call LobbyBootstrap.RunDev() from a console entry point.
/// </summary>
public static class LobbyBootstrap
{
    private static LobbyNavigationService? _nav;

    public static LobbyNavigationService Build()
    {
        var fsm = new GameStateMachine();
        _nav = new LobbyNavigationService(fsm);
        return _nav;
    }

    /// <summary>
    /// Creates one instance of each game module so they can be registered
    /// in the lobby's game catalogue.
    /// </summary>
    public static IReadOnlyList<OpenGame.Core.Interfaces.IGameModule> CreateGameCatalogue() =>
        new OpenGame.Core.Interfaces.IGameModule[]
        {
            new DouDizhuModule(),
            new XiangQiModule(),
            new ShengJiModule()
        };

    /// <summary>
    /// Developer smoke test: boots the lobby, enters DouDizhu with seed 42,
    /// applies a bid action, then exits. Also runs the full test suite.
    /// Run from a Unity Editor MenuItem or a standalone harness.
    /// </summary>
    public static string RunDev()
    {
        var sb = new System.Text.StringBuilder();

        // ── Run tests ──────────────────────────────────────────────────────────
        DouDizhuTests.Register();
        var suite = ReplayTestRunner.RunAll();
        sb.AppendLine(suite.Summary());

        // ── Navigation smoke test ──────────────────────────────────────────────
        var nav = Build();
        var ddz = new DouDizhuModule();

        bool entered = nav.EnterGame(ddz, DifficultyLevel.Easy, seed: 42);
        sb.AppendLine($"EnterGame(DouDizhu): {(entered ? "OK" : "FAIL")}");

        var snap = ddz.GetState();
        sb.AppendLine($"Phase after StartMatch: {snap.Phase}");

        // Bid: first seat bids 3
        var state = ddz.InternalState;
        bool bidOk = ddz.ApplyAction(new GameAction
        {
            ActionType = "CallScore",
            ActorSeat  = state.ActiveSeat,
            Payload    = new System.Collections.Generic.Dictionary<string,object>{["Score"]=3}
        });
        sb.AppendLine($"Bid 3 accepted: {bidOk}");
        sb.AppendLine($"Phase after bid: {ddz.GetState().Phase}, LandlordSeat: {state.LandlordSeat}");

        bool exited = nav.ExitToLobby();
        sb.AppendLine($"ExitToLobby: {(exited ? "OK" : "FAIL")}");

        return sb.ToString();
    }
}
