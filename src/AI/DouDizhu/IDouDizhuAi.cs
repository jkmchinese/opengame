using OpenGame.Core.Models;
using OpenGame.GameModules.DouDizhu;

namespace OpenGame.AI.DouDizhu;

internal interface IDouDizhuAi
{
    DifficultyLevel Difficulty { get; }
    GameAction DecideWithState(DouDizhuState state, int seat, int seed);
}
