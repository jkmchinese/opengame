using Godot;

namespace OpenGame.Godot;

public partial class ResultUI : Control
{
    private Button? _backButton;
    private Label? _resultLabel;

    public override void _Ready()
    {
        _resultLabel = GetNode<Label>("VBoxContainer/ResultLabel");
        _backButton = GetNode<Button>("VBoxContainer/BackButton");
        _backButton.Pressed += OnBackPressed;
        
        _resultLabel.Text = "Game Finished!";
    }

    private void OnBackPressed()
    {
        GetTree().ChangeSceneToFile("res://scenes/LobbyScene.tscn");
    }
}
