using System.Collections.Generic;

namespace OpenGame.GameModules.DouDizhu;

public enum DouDizhuPhase
{
    Uninitialized,
    Dealing,
    Bidding,   // 叫/抢地主
    Playing,
    Finished
}

public sealed class DouDizhuState
{
    public DouDizhuPhase Phase { get; set; } = DouDizhuPhase.Uninitialized;

    // Seat 0/1/2
    public List<Card>[] Hands { get; } = { new(), new(), new() };
    public List<Card> HoleCards { get; } = new();

    public int LandlordSeat { get; set; } = -1;
    public int ActiveSeat { get; set; }
    public int TurnNumber { get; set; }

    // Current trick on table
    public List<Card> TableCards { get; set; } = new();
    public int TableLeaderSeat { get; set; }
    public int ConsecutivePasses { get; set; }

    // Bidding
    public int BidStartSeat { get; set; }
    public int[] BidScores { get; } = { 0, 0, 0 };
    public int HighestBid { get; set; }
    public int BidRound { get; set; }

    // Multiplier
    public int BaseMultiplier { get; set; } = 1;
    public int BombCount { get; set; }

    public int ResultWinnerSeat { get; set; } = -1;
}
