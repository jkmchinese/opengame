using System.Collections.Generic;

namespace OpenGame.GameModules.ShengJi;

public enum ShengJiPhase
{
    Init,
    TrumpDeclaration,   // players may declare trump; then 主家 is decided
    KittyExchange,      // 主家 (seat 0 for now) swaps 8 cards with kitty
    Playing,            // 25 tricks
    Scoring,
    Finished
}

/// <summary>Full runtime state for one round of 升级.</summary>
public sealed class ShengJiState
{
    public ShengJiPhase Phase { get; set; } = ShengJiPhase.Init;

    // ─── teams ────────────────────────────────────────────────────────────────
    // Seats 0 and 2 are on team A; seats 1 and 3 are on team B.
    // ZhuangSeat (主家): the seat that won the kitty and declared trump.
    public int ZhuangSeat { get; set; } = 0;                  // 主家 seat
    public int ZhuangTeam => ZhuangSeat % 2;                  // 0 or 1

    // Each team's current 级 (level rank, 2=2 … 14=A)
    public int[] TeamLevel { get; set; } = { 2, 2 };          // [team0, team1]

    // ─── trump ────────────────────────────────────────────────────────────────
    public TrumpContext Trump { get; set; } = new TrumpContext(2, ShengJiSuit.None);

    // ─── hands & kitty ────────────────────────────────────────────────────────
    public List<ShengJiCard>[] Hands  { get; set; } = new List<ShengJiCard>[4];
    public List<ShengJiCard>   Kitty  { get; set; } = new List<ShengJiCard>();

    // ─── trump declaration ────────────────────────────────────────────────────
    // Tracks the best declaration seen so far: (suit, strength 1=single 2=pair)
    public ShengJiSuit DeclaredSuit     { get; set; } = ShengJiSuit.None;
    public int         DeclaredStrength { get; set; } = 0;   // 0=none, 1=single, 2=pair
    public int         DeclaredBySeat   { get; set; } = -1;
    public int         DeclarationPassCount { get; set; } = 0;

    // ─── playing ──────────────────────────────────────────────────────────────
    public int            LeadSeat    { get; set; } = 0;   // who leads current trick
    public int            ActiveSeat  { get; set; } = 0;   // whose turn it is now
    public int            TrickNumber { get; set; } = 0;   // 0-based (max 24)

    // Cards played in the current trick (indexed by seat)
    public ShengJiPlay?[] CurrentTrick { get; set; } = new ShengJiPlay?[4];
    public int            TrickPlayed  { get; set; } = 0;  // how many seats have played

    // ─── scoring ─────────────────────────────────────────────────────────────
    // Points accumulated by each team from won tricks (not counting kitty yet)
    public int[] TeamPoints { get; set; } = { 0, 0 };

    // ─── result ───────────────────────────────────────────────────────────────
    public bool   IsFinished   { get; set; } = false;
    public int    WinnerTeam   { get; set; } = -1;   // 0 or 1
    public string ResultType   { get; set; } = "Ongoing";
    public int    TurnNumber   { get; set; } = 0;
}
