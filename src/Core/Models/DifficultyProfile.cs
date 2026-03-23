namespace OpenGame.Core.Models;

/// <summary>
/// Tunable runtime profile for each difficulty.
/// Used by AI modules and future UI pacing logic.
/// </summary>
public readonly record struct DifficultyProfile(
    int ThinkDelayMs,
    double MistakeRate,
    int SearchDepth)
{
    public static DifficultyProfile For(DifficultyLevel level) => level switch
    {
        DifficultyLevel.Easy   => new DifficultyProfile(350, 0.20, 1),
        DifficultyLevel.Normal => new DifficultyProfile(180, 0.08, 2),
        DifficultyLevel.Hard   => new DifficultyProfile(90, 0.02, 4),
        _                      => new DifficultyProfile(200, 0.10, 2)
    };
}
