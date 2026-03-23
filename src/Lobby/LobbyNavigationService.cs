using OpenGame.Core.Interfaces;
using OpenGame.Core.Models;
using OpenGame.Core.State;

namespace OpenGame.Lobby;

public sealed class LobbyNavigationService
{
    private readonly GameStateMachine _stateMachine;
    private IGameModule? _activeModule;

    public LobbyNavigationService(GameStateMachine stateMachine)
    {
        _stateMachine = stateMachine;
        _stateMachine.ToLobby();
    }

    public bool EnterGame(IGameModule module, DifficultyLevel difficulty, int seed)
    {
        if (_stateMachine.State != RuntimeState.Lobby)
        {
            return false;
        }

        _activeModule = module;
        _activeModule.Init(difficulty);
        _activeModule.StartMatch(seed);
        _stateMachine.ToInGame();
        return true;
    }

    public bool ExitToLobby()
    {
        if (_activeModule is null)
        {
            return false;
        }

        _activeModule.Reset();
        _activeModule = null;
        _stateMachine.ToLobby();
        return true;
    }
}
