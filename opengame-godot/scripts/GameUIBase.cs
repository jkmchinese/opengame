using Godot;
using System;
using System.IO;
using System.Text;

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
}
