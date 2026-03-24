using System.Collections.Generic;
using OpenGame.Core.Models;
using OpenGame.Core.State;
using OpenGame.GameModules.DouDizhu;
using OpenGame.GameModules.XiangQi;
using OpenGame.GameModules.ShengJi;
using OpenGame.Lobby;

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
}
