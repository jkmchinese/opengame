using OpenGame.Core.Models;

namespace OpenGame.AI.Interfaces;

public interface IAiPolicy
{
    DifficultyLevel Difficulty { get; }

    GameAction Decide(GameSnapshot snapshot, int seatIndex, int seed);
}
