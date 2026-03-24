using OpenGame.Core.Models;

namespace OpenGame.Godot;

public sealed class GameSession
{
    public DifficultyLevel Difficulty { get; init; } = DifficultyLevel.Easy;
    public int Seed { get; init; } = 42;

    // Fallback storage for cross-scene runtime settings when autoload is unavailable.
    public static GameSession Current { get; set; } = new();
}