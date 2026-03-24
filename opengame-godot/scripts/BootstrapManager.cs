using Godot;
using System;
using System.Linq;
using OpenGame.Core.Models;
using OpenGame.Core.State;
using OpenGame.Lobby;

namespace OpenGame.Godot;

public partial class BootstrapManager : Node
{
    private GameStateMachine _stateMachine;
    private LobbyNavigationService _navigationService;
    private GameSession _session = new();

    public override void _Ready()
    {
        GetTree().Paused = false;

        _stateMachine = new GameStateMachine();
        _navigationService = new LobbyNavigationService(_stateMachine);
        
        GD.Print("Bootstrap: Initialized");
    }

    public void EnterGame(string gameName, DifficultyLevel difficulty, int seed)
    {
        var catalogue = LobbyBootstrap.CreateGameCatalogue();
        var module = catalogue.FirstOrDefault(m => m.GameType.ToString() == gameName);

        if (module != null)
        {
            _navigationService.EnterGame(module, difficulty, seed);
            GD.Print($"Entering {gameName} at {difficulty}");
        }
        else
        {
            GD.PrintErr($"Game module not found: {gameName}");
        }
    }

    public void ExitToLobby()
    {
        _navigationService.ExitToLobby();
    }

    public LobbyNavigationService GetNavigationService() => _navigationService;

    public void SetSession(GameSession session)
    {
        _session = session;
    }

    public GameSession GetSession() => _session;
}
