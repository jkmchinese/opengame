using Godot;

namespace OpenGame.Godot;

public abstract partial class GameUIBase : Control
{
    public override void _Ready()
    {
        // Keep UI responsive even if debugger left the tree paused.
        GetTree().Paused = false;
        OnGameReady();
    }

    protected abstract void OnGameReady();

    protected void Exit()
    {
        GetTree().ChangeSceneToFile("res://scenes/LobbyScene.tscn");
    }

    protected void ShowResult(string winner)
    {
        GetTree().ChangeSceneToFile("res://scenes/ResultScene.tscn");
    }
}
