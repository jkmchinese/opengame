using Godot;
using System;
using System.IO;
using System.Text;
using OpenGame.Core.Models;

namespace OpenGame.Godot;

public static class MatchLogger
{
    private static readonly object Sync = new();
    private static StreamWriter? _writer;

    public static string CurrentLogPath { get; private set; } = string.Empty;

    public static void StartSession(string gameName, DifficultyLevel difficulty, int seed)
    {
        lock (Sync)
        {
            EndSessionInternal();

            try
            {
                string logsDir = ProjectSettings.GlobalizePath("user://logs");
                Directory.CreateDirectory(logsDir);

                string fileName = $"{gameName}_{DateTime.Now:yyyyMMdd_HHmmss_fff}_d{(int)difficulty}_s{seed}.log";
                CurrentLogPath = Path.Combine(logsDir, fileName);

                _writer = new StreamWriter(
                    new FileStream(CurrentLogPath, FileMode.Create, System.IO.FileAccess.Write, FileShare.Read),
                    new UTF8Encoding(encoderShouldEmitUTF8Identifier: false))
                {
                    AutoFlush = true
                };

                Log($"SESSION START game={gameName} difficulty={difficulty} seed={seed}");
                Log($"LOG FILE {CurrentLogPath}");
            }
            catch (Exception ex)
            {
                GD.PrintErr($"[MatchLogger] Failed to start session: {ex.Message}");
            }
        }
    }

    public static void Log(string message)
    {
        string line = $"[{DateTime.Now:HH:mm:ss.fff}] {message}";

        lock (Sync)
        {
            GD.Print(line);
            Console.WriteLine(line);

            try
            {
                _writer?.WriteLine(line);
            }
            catch (Exception ex)
            {
                GD.PrintErr($"[MatchLogger] Failed to write log: {ex.Message}");
            }
        }
    }

    public static void EndSession(string reason)
    {
        lock (Sync)
        {
            if (_writer is not null)
            {
                Log($"SESSION END reason={reason}");
            }
            EndSessionInternal();
        }
    }

    private static void EndSessionInternal()
    {
        try
        {
            _writer?.Dispose();
        }
        catch
        {
            // Ignore dispose failures during shutdown.
        }

        _writer = null;
        CurrentLogPath = string.Empty;
    }
}