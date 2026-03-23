using OpenGame.Core.Models;

namespace OpenGame.Core.State;

public sealed class GameStateMachine
{
    public RuntimeState State { get; private set; } = RuntimeState.Uninitialized;

    public void ToLobby()
    {
        State = RuntimeState.Lobby;
    }

    public void ToInGame()
    {
        State = RuntimeState.InGame;
    }

    public void ToPaused()
    {
        State = RuntimeState.Paused;
    }

    public void ToResult()
    {
        State = RuntimeState.Result;
    }

    public void Reset()
    {
        State = RuntimeState.Uninitialized;
    }
}
