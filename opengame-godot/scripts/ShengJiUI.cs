using Godot;
using OpenGame.Core.Models;
using OpenGame.GameModules.ShengJi;

namespace OpenGame.Godot;

public partial class ShengJiUI : GameUIBase
{
    private ShengJiModule _shengJiModule;
    private Label _statusLabel;

    protected override void OnGameReady()
    {
        _shengJiModule = new ShengJiModule();
        _shengJiModule.Init(DifficultyLevel.Easy);
        _shengJiModule.StartMatch(42);

        _statusLabel = GetNode<Label>("VBoxContainer/StatusLabel");
        UpdateDisplay();
    }

    private void UpdateDisplay()
    {
        var state = _shengJiModule.InternalState;
        _statusLabel.Text = $"Phase: {state.Phase}\nTrick: {state.TrickNumber}/25";
    }
}
