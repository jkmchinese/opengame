namespace OpenGame.GameModules.DouDizhu;

public enum HandType
{
    Invalid = 0,
    Single,           // 单张
    Pair,             // 对子
    Triple,           // 三张
    TriplePlusSingle, // 三带一
    TriplePlusPair,   // 三带二
    Sequence,         // 顺子 5+
    SequencePair,     // 连对 3+
    Airplane,         // 飞机 2+ triples
    AirplanePlusSingles,
    AirplanePlusPairs,
    Bomb,             // 炸弹
    RocketBomb        // 王炸
}
