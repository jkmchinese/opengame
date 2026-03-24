using Godot;
using System;
using System.IO;
using System.Text;
using System.Linq;

namespace OpenGame.Godot;

public abstract partial class GameUIBase : Control
{
    private static readonly Color HeaderTitleColor = new("#f5ecd7");
    private static readonly Color HeaderStatusColor = new("#e8d7b4");
    private static readonly Color ActionTextColor = new("#fff4dc");
    private static readonly Color ActionDisabledTextColor = new("#a8997c");
    private static readonly Color BackButtonTextColor = new("#f1e2c4");

    private Button? _debugToggleButton;
    private Control? _debugPanel;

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

    protected void ConfigureDebugPanel(Button? toggleButton, Control? panel)
    {
        _debugToggleButton = toggleButton;
        _debugPanel = panel;

        if (_debugToggleButton is null || _debugPanel is null)
        {
            return;
        }

        _debugToggleButton.Pressed += ToggleDebugPanel;
        ApplySecondaryButtonStyle(_debugToggleButton);
        SetDebugPanelVisible(false);
    }

    protected void ApplyCommonGameLayoutStyle(
        Label? titleLabel,
        Label? statusLabel,
        HBoxContainer? actionBar,
        Button? backButton)
    {
        if (titleLabel is not null)
        {
            titleLabel.AddThemeColorOverride("font_color", HeaderTitleColor);
            titleLabel.AddThemeFontSizeOverride("font_size", 28);
            titleLabel.HorizontalAlignment = HorizontalAlignment.Center;
        }

        if (statusLabel is not null)
        {
            statusLabel.AddThemeColorOverride("font_color", HeaderStatusColor);
            statusLabel.AddThemeFontSizeOverride("font_size", 18);
        }

        if (actionBar is not null)
        {
            foreach (var actionButton in actionBar.GetChildren().OfType<Button>())
            {
                ApplyPrimaryButtonStyle(actionButton);
            }
        }

        if (backButton is not null)
        {
            ApplySecondaryButtonStyle(backButton);
            backButton.AddThemeColorOverride("font_color", BackButtonTextColor);
        }
    }

    protected void CopyDebugSummaryToClipboard(string title, string summary)
    {
        string content = BuildDebugSummary(title, summary);
        DisplayServer.ClipboardSet(content);
        GD.Print($"[DebugSummary] Copied summary for {title} to clipboard.");
    }

    protected string SaveDebugSummaryToFile(string gameName, string summary)
    {
        string content = BuildDebugSummary(gameName, summary);
        string outputDir = ProjectSettings.GlobalizePath("user://logs/debug-summaries");
        Directory.CreateDirectory(outputDir);

        string fileName = $"{gameName}_{DateTime.Now:yyyyMMdd_HHmmss_fff}_summary.txt";
        string fullPath = Path.Combine(outputDir, fileName);
        File.WriteAllText(fullPath, content, new UTF8Encoding(false));
        GD.Print($"[DebugSummary] Saved summary to {fullPath}");
        return fullPath;
    }

    private static string BuildDebugSummary(string title, string summary)
    {
        return
            $"=== {title} 调试摘要 ===\n" +
            $"时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss}\n\n" +
            summary.Trim() + "\n";
    }

    private void ToggleDebugPanel()
    {
        SetDebugPanelVisible(!(_debugPanel?.Visible ?? false));
    }

    private void SetDebugPanelVisible(bool visible)
    {
        if (_debugPanel is null || _debugToggleButton is null)
        {
            return;
        }

        _debugPanel.Visible = visible;
        _debugToggleButton.Text = visible ? "收起调试面板" : "展开调试面板";
    }

    protected void ApplyPrimaryButtonStyle(Button button)
    {
        button.CustomMinimumSize = new Vector2(0, 46);
        button.AddThemeColorOverride("font_color", ActionTextColor);
        button.AddThemeColorOverride("font_disabled_color", ActionDisabledTextColor);
        button.AddThemeStyleboxOverride("normal", BuildButtonStyle("#705132", "#d6b078"));
        button.AddThemeStyleboxOverride("hover", BuildButtonStyle("#81613d", "#e4c18c"));
        button.AddThemeStyleboxOverride("pressed", BuildButtonStyle("#5b422a", "#c19f6e"));
        button.AddThemeStyleboxOverride("disabled", BuildButtonStyle("#4a4339", "#7a6d5a"));
    }

    protected void ApplySecondaryButtonStyle(Button button)
    {
        button.CustomMinimumSize = new Vector2(0, 40);
        button.AddThemeColorOverride("font_color", new Color("#efe0c2"));
        button.AddThemeColorOverride("font_disabled_color", ActionDisabledTextColor);
        button.AddThemeStyleboxOverride("normal", BuildButtonStyle("#4f3b2f", "#9e876b"));
        button.AddThemeStyleboxOverride("hover", BuildButtonStyle("#614837", "#b19877"));
        button.AddThemeStyleboxOverride("pressed", BuildButtonStyle("#3f3026", "#8f765b"));
        button.AddThemeStyleboxOverride("disabled", BuildButtonStyle("#3c3730", "#6f6659"));
    }

    protected void ApplyInfoCardStyle(PanelContainer panel, Label? label)
    {
        panel.AddThemeStyleboxOverride("panel", BuildCardStyle("#2f241c", "#9f8760"));
        panel.CustomMinimumSize = new Vector2(0, 64);

        if (label is not null)
        {
            label.AddThemeColorOverride("font_color", new Color("#f2e4c7"));
            label.AddThemeFontSizeOverride("font_size", 14);
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        }
    }

    private static StyleBoxFlat BuildButtonStyle(string fillColorHex, string borderColorHex)
    {
        var style = new StyleBoxFlat
        {
            BgColor = new Color(fillColorHex),
            BorderColor = new Color(borderColorHex),
            BorderWidthBottom = 2,
            BorderWidthTop = 2,
            BorderWidthLeft = 2,
            BorderWidthRight = 2,
            CornerRadiusTopLeft = 6,
            CornerRadiusTopRight = 6,
            CornerRadiusBottomLeft = 6,
            CornerRadiusBottomRight = 6,
            ContentMarginLeft = 10,
            ContentMarginRight = 10,
            ContentMarginTop = 6,
            ContentMarginBottom = 6
        };
        return style;
    }

    private static StyleBoxFlat BuildCardStyle(string fillColorHex, string borderColorHex)
    {
        return new StyleBoxFlat
        {
            BgColor = new Color(fillColorHex),
            BorderColor = new Color(borderColorHex),
            BorderWidthBottom = 2,
            BorderWidthTop = 2,
            BorderWidthLeft = 2,
            BorderWidthRight = 2,
            CornerRadiusTopLeft = 8,
            CornerRadiusTopRight = 8,
            CornerRadiusBottomLeft = 8,
            CornerRadiusBottomRight = 8,
            ContentMarginLeft = 10,
            ContentMarginRight = 10,
            ContentMarginTop = 8,
            ContentMarginBottom = 8
        };
    }
}
