using System.Collections.Generic;
using OpenGame.Core.Models;
using OpenGame.GameModules.XiangQi;

namespace OpenGame.Tests;

public static class XiangQiTests
{
    public static void Register()
    {
        ReplayTestRunner.Register("Initial board has 32 pieces",          Test_InitialBoardPieceCount);
        ReplayTestRunner.Register("Red side has 16 pieces",               Test_RedSidePieceCount);
        ReplayTestRunner.Register("Black side has 16 pieces",             Test_BlackSidePieceCount);
        ReplayTestRunner.Register("Generals in correct positions",        Test_GeneralsPosition);
        ReplayTestRunner.Register("Chariot pseudo-moves from (0,0)",      Test_ChariotMoves);
        ReplayTestRunner.Register("Horse blocked by adjacent piece",      Test_HorseBlocked);
        ReplayTestRunner.Register("Elephant cannot cross river",          Test_ElephantNoCrossRiver);
        ReplayTestRunner.Register("Pawn forward-only before river",       Test_PawnBeforeRiver);
        ReplayTestRunner.Register("Pawn forward+sideways after river",    Test_PawnAfterRiver);
        ReplayTestRunner.Register("Cannon slides but no capture direct",  Test_CannonNoCaptureWithoutScreen);
        ReplayTestRunner.Register("Cannon captures over one screen",      Test_CannonCapturesOverScreen);
        ReplayTestRunner.Register("Check detected (chariot aims king)",   Test_CheckDetected);
        ReplayTestRunner.Register("Checkmate detected",                   Test_CheckmateDetected);
        ReplayTestRunner.Register("Module surrender ends game",           Test_ModuleSurrender);
        ReplayTestRunner.Register("Module reset clears board",            Test_ModuleReset);
        ReplayTestRunner.Register("Flying general prevents move",         Test_FlyingGeneral);
    }

    // ─── board & setup ────────────────────────────────────────────────────────

    private static TestResult Test_InitialBoardPieceCount()
    {
        var b = Board.Initial();
        int total = b.CountPieces(PieceColor.Red) + b.CountPieces(PieceColor.Black);
        return total == 32 ? TestResult.Ok() : TestResult.Fail($"Expected 32 got {total}");
    }

    private static TestResult Test_RedSidePieceCount()
    {
        var b = Board.Initial();
        int n = b.CountPieces(PieceColor.Red);
        return n == 16 ? TestResult.Ok() : TestResult.Fail($"Expected 16 red got {n}");
    }

    private static TestResult Test_BlackSidePieceCount()
    {
        var b = Board.Initial();
        int n = b.CountPieces(PieceColor.Black);
        return n == 16 ? TestResult.Ok() : TestResult.Fail($"Expected 16 black got {n}");
    }

    private static TestResult Test_GeneralsPosition()
    {
        var b = Board.Initial();
        var (rc, rr) = b.FindGeneral(PieceColor.Red);
        var (bc, br) = b.FindGeneral(PieceColor.Black);
        if (rc != 4 || rr != 0) return TestResult.Fail($"Red general at ({rc},{rr})");
        if (bc != 4 || br != 9) return TestResult.Fail($"Black general at ({bc},{br})");
        return TestResult.Ok();
    }

    // ─── piece movement ───────────────────────────────────────────────────────

    private static TestResult Test_ChariotMoves()
    {
        // Minimal board: red chariot at (0,0), nothing else except two generals
        var b = new Board();
        b.Set(0, 0, new Piece(PieceType.Chariot, PieceColor.Red));
        b.Set(4, 0, new Piece(PieceType.General, PieceColor.Red));
        b.Set(4, 9, new Piece(PieceType.General, PieceColor.Black));
        var moves = MoveGenerator.GetPseudoLegalMoves(b, PieceColor.Red);
        // Chariot at (0,0) can slide right along row 0 (cols 1-3, then blocked by general at 4)
        // and up along col 0 (rows 1-9)
        int chariotMoves = 0;
        foreach (var m in moves)
            if (m.FromCol == 0 && m.FromRow == 0) chariotMoves++;
        // right: 3 squares (cols 1,2,3), can capture general at 4 = 4 moves; up: 9 squares
        return chariotMoves >= 10 ? TestResult.Ok() : TestResult.Fail($"Only {chariotMoves} chariot moves");
    }

    private static TestResult Test_HorseBlocked()
    {
        // Red horse at (1,0), adjacent square (1,1) is occupied — all upward moves blocked
        var b = new Board();
        b.Set(1, 0, new Piece(PieceType.Horse,   PieceColor.Red));
        b.Set(1, 1, new Piece(PieceType.Pawn,    PieceColor.Red)); // blocks upward leg
        b.Set(4, 0, new Piece(PieceType.General, PieceColor.Red));
        b.Set(4, 9, new Piece(PieceType.General, PieceColor.Black));
        var moves = MoveGenerator.GetPseudoLegalMoves(b, PieceColor.Red);
        // (1,1) blocks (2,2) and (0,2);  (0,0) is also safe
        // legal: (0,0) via block (0,1) if clear, (2,0) via block (2,1) if clear hmm...
        // Check no move goes to row 2 via col 1 leg
        foreach (var m in moves)
            if (m.FromCol == 1 && m.FromRow == 0 && m.ToRow == 2)
                return TestResult.Fail($"Horse should be blocked from row 2 via (1,1), got ({m.ToCol},{m.ToRow})");
        return TestResult.Ok();
    }

    private static TestResult Test_ElephantNoCrossRiver()
    {
        var b = new Board();
        b.Set(2, 3, new Piece(PieceType.Elephant, PieceColor.Red));
        b.Set(4, 0, new Piece(PieceType.General,  PieceColor.Red));
        b.Set(4, 9, new Piece(PieceType.General,  PieceColor.Black));
        var moves = MoveGenerator.GetPseudoLegalMoves(b, PieceColor.Red);
        foreach (var m in moves)
            if (m.FromCol == 2 && m.FromRow == 3 && m.ToRow >= 5)
                return TestResult.Fail($"Elephant crossed river to row {m.ToRow}");
        return TestResult.Ok();
    }

    private static TestResult Test_PawnBeforeRiver()
    {
        // Red pawn at (4,3) — has NOT crossed river (row < 5)
        var b = new Board();
        b.Set(4, 3, new Piece(PieceType.Pawn,    PieceColor.Red));
        b.Set(4, 0, new Piece(PieceType.General, PieceColor.Red));
        b.Set(4, 9, new Piece(PieceType.General, PieceColor.Black));
        var moves = MoveGenerator.GetPseudoLegalMoves(b, PieceColor.Red);
        foreach (var m in moves)
            if (m.FromCol == 4 && m.FromRow == 3 && m.ToRow != 4)
                return TestResult.Fail($"Pawn moved sideways before river: to ({m.ToCol},{m.ToRow})");
        return TestResult.Ok();
    }

    private static TestResult Test_PawnAfterRiver()
    {
        // Red pawn at (4,6) — has crossed river (row >= 5)
        var b = new Board();
        b.Set(4, 6, new Piece(PieceType.Pawn,    PieceColor.Red));
        b.Set(4, 0, new Piece(PieceType.General, PieceColor.Red));
        b.Set(4, 9, new Piece(PieceType.General, PieceColor.Black));
        var moves = MoveGenerator.GetPseudoLegalMoves(b, PieceColor.Red);
        bool hasSideways = false;
        foreach (var m in moves)
            if (m.FromCol == 4 && m.FromRow == 6 && m.ToRow == 6)
                hasSideways = true;
        return hasSideways ? TestResult.Ok() : TestResult.Fail("Pawn should have sideways move after crossing river");
    }

    private static TestResult Test_CannonNoCaptureWithoutScreen()
    {
        // Red cannon at (4,2), Red general at (4,0), enemy piece at (4,7) with nothing between
        var b = new Board();
        b.Set(4, 2, new Piece(PieceType.Cannon,  PieceColor.Red));
        b.Set(4, 0, new Piece(PieceType.General, PieceColor.Red));
        b.Set(4, 7, new Piece(PieceType.Pawn,    PieceColor.Black));
        b.Set(4, 9, new Piece(PieceType.General, PieceColor.Black));
        var pseudoMoves = MoveGenerator.GetPseudoLegalMoves(b, PieceColor.Red);
        // Cannon at (4,2) going up: squares 3,4,5,6 are empty (slides), then hits (4,7)
        // It should NOT be able to capture (4,7) because there is no screen between cannon and target
        bool canCapture = false;
        foreach (var m in pseudoMoves)
            if (m.FromCol == 4 && m.FromRow == 2 && m.ToCol == 4 && m.ToRow == 7)
                canCapture = true;
        return !canCapture ? TestResult.Ok() : TestResult.Fail("Cannon should not capture without screen");
    }

    private static TestResult Test_CannonCapturesOverScreen()
    {
        // Red cannon at (4,2), Red general at (4,0), screen piece at (4,5), enemy at (4,7)
        var b = new Board();
        b.Set(4, 2, new Piece(PieceType.Cannon,   PieceColor.Red));
        b.Set(4, 0, new Piece(PieceType.General,  PieceColor.Red));
        b.Set(4, 5, new Piece(PieceType.Pawn,     PieceColor.Red));  // screen
        b.Set(4, 7, new Piece(PieceType.Chariot,  PieceColor.Black)); // target
        b.Set(4, 9, new Piece(PieceType.General,  PieceColor.Black));
        var pseudoMoves = MoveGenerator.GetPseudoLegalMoves(b, PieceColor.Red);
        bool canCapture = false;
        foreach (var m in pseudoMoves)
            if (m.FromCol == 4 && m.FromRow == 2 && m.ToCol == 4 && m.ToRow == 7)
                canCapture = true;
        return canCapture ? TestResult.Ok() : TestResult.Fail("Cannon should capture over screen");
    }

    // ─── check / checkmate ────────────────────────────────────────────────────

    private static TestResult Test_CheckDetected()
    {
        // Red general at (4,0), black chariot at (4,5), nothing between on col 4
        var b = new Board();
        b.Set(4, 0, new Piece(PieceType.General, PieceColor.Red));
        b.Set(4, 5, new Piece(PieceType.Chariot, PieceColor.Black));
        b.Set(4, 9, new Piece(PieceType.General, PieceColor.Black));
        return CheckDetector.IsInCheck(b, PieceColor.Red)
            ? TestResult.Ok()
            : TestResult.Fail("Red general should be in check");
    }

    private static TestResult Test_CheckmateDetected()
    {
        // Setup: red general at (4,0), no advisors
        // Black chariots covering all escape squares, flying-general blocks capture
        // Red:   general (4,0)
        // Black: chariot (4,1) — directly attacks general
        //        chariot (3,0) — covers (3,0)
        //        chariot (5,0) — covers (5,0)
        //        general (4,9) — flying-general if red moves to (4,1)
        var b = new Board();
        b.Set(4, 0, new Piece(PieceType.General, PieceColor.Red));
        b.Set(4, 1, new Piece(PieceType.Chariot, PieceColor.Black));
        b.Set(3, 0, new Piece(PieceType.Chariot, PieceColor.Black));
        b.Set(5, 0, new Piece(PieceType.Chariot, PieceColor.Black));
        b.Set(4, 9, new Piece(PieceType.General, PieceColor.Black));

        return CheckDetector.IsCheckmate(b, PieceColor.Red)
            ? TestResult.Ok()
            : TestResult.Fail("Should be checkmate for red");
    }

    // ─── module integration ───────────────────────────────────────────────────

    private static TestResult Test_ModuleSurrender()
    {
        var mod = new XiangQiModule();
        mod.Init(DifficultyLevel.Easy);
        mod.StartMatch(1);
        bool ok = mod.ApplyAction(new GameAction { ActionType = "Surrender", ActorSeat = 0 });
        if (!ok) return TestResult.Fail("Surrender should be accepted");
        var result = mod.JudgeResult();
        if (!result.IsFinished)    return TestResult.Fail("Game should be finished");
        if (result.ResultType != "Surrender") return TestResult.Fail($"ResultType={result.ResultType}");
        return TestResult.Ok();
    }

    private static TestResult Test_ModuleReset()
    {
        var mod = new XiangQiModule();
        mod.Init(DifficultyLevel.Easy);
        mod.StartMatch(1);
        mod.Reset();
        var state = mod.InternalState;
        if (state.TurnNumber   != 0)          return TestResult.Fail("TurnNumber not reset");
        if (state.ActiveColor  != PieceColor.Red) return TestResult.Fail("ActiveColor not reset");
        if (state.IsFinished)                 return TestResult.Fail("IsFinished should be false");
        return TestResult.Ok();
    }

    private static TestResult Test_FlyingGeneral()
    {
        // Set up: red general (4,0), black general (4,9), nothing between in col 4
        var b = new Board();
        b.Set(4, 0, new Piece(PieceType.General, PieceColor.Red));
        b.Set(4, 9, new Piece(PieceType.General, PieceColor.Black));
        return CheckDetector.HasFlyingGeneral(b)
            ? TestResult.Ok()
            : TestResult.Fail("Flying general not detected");
    }
}
