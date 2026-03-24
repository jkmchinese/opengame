using Godot;
using System;
using OpenGame.Core.Models;

namespace OpenGame.Godot;

public partial class LobbyUI : Control
{
    private DifficultyLevel _selectedDifficulty = DifficultyLevel.Easy;
    private Label? _titleLabel;

    public override void _Ready()
    {
        // If the game was left paused in the debugger, UI input will appear dead.
        GetTree().Paused = false;

        _titleLabel = GetNodeOrNull<Label>("VBoxContainer/TitleLabel");
        if (_titleLabel is not null)
        {
            _titleLabel.Text = "OpenGame (Ready)";
        }

        ConnectButtons();
    }

    private void ConnectButtons()
    {
        var ddButton = GetNode<Button>("VBoxContainer/DouDizhuButton");
        var xqButton = GetNode<Button>("VBoxContainer/XiangQiButton");
        var sjButton = GetNode<Button>("VBoxContainer/ShengJiButton");
        var diffSelect = GetNode<OptionButton>("VBoxContainer/DifficultySelect");

        ddButton.Pressed += () => StartGame("DouDizhu", "DouDizhuScene.tscn");
        xqButton.Pressed += () => StartGame("XiangQi", "XiangQiScene.tscn");
        sjButton.Pressed += () => StartGame("ShengJi", "ShengJiScene.tscn");
        diffSelect.ItemSelected += idx => _selectedDifficulty = (DifficultyLevel)(idx + 1);
    }

    private void StartGame(string gameName, string scenePath)
    {
        int seed = Random.Shared.Next();

        var session = new GameSession
        {
            Difficulty = _selectedDifficulty,
            Seed = seed
        };

        GameSession.Current = session;

        var bootstrap = GetNodeOrNull<BootstrapManager>("/root/BootstrapManager");
        if (bootstrap is not null)
        {
            bootstrap.SetSession(session);
        }

        if (_titleLabel is not null)
        {
            _titleLabel.Text = $"Opening {gameName} (seed={seed})...";
        }
        GetTree().ChangeSceneToFile("res://scenes/" + scenePath);
    }
}
