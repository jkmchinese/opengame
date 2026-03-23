using System.Collections.Generic;
using System.Linq;
using OpenGame.Core.Models;

namespace OpenGame.Tests;

/// <summary>
/// A single replay step: apply the action and verify the expected outcome.
/// </summary>
public sealed class ReplayStep
{
    public GameAction Action { get; init; } = new();
    public bool ExpectedAccepted { get; init; } = true;
    public string? ExpectedPhase { get; init; }
    public int? ExpectedActiveSeat { get; init; }
    public bool? ExpectedFinished { get; init; }
}

/// <summary>
/// Lightweight synchronous test harness – no external test runner required.
/// Runs all registered test cases and reports results to the console.
/// Can be invoked from a Unity Editor script or a standalone CLI test runner.
/// </summary>
public static class ReplayTestRunner
{
    private static readonly List<(string Name, System.Func<TestResult> Run)> _cases = new();

    public static void Register(string name, System.Func<TestResult> run)
        => _cases.Add((name, run));

    public static TestSuiteResult RunAll()
    {
        var results = new List<TestResult>();
        foreach (var (name, run) in _cases)
        {
            var r = run();
            r.Name = name;
            results.Add(r);
        }
        return new TestSuiteResult(results);
    }
}

public sealed class TestResult
{
    public string Name { get; set; } = string.Empty;
    public bool Passed { get; set; }
    public string? FailureMessage { get; set; }

    public static TestResult Ok() => new() { Passed = true };
    public static TestResult Fail(string msg) => new() { Passed = false, FailureMessage = msg };
}

public sealed class TestSuiteResult
{
    private readonly List<TestResult> _results;

    public TestSuiteResult(List<TestResult> results) => _results = results;

    public int Total => _results.Count;
    public int Passed => _results.Count(r => r.Passed);
    public int Failed => Total - Passed;

    public string Summary()
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"=== Test Suite: {Passed}/{Total} passed ===");
        foreach (var r in _results)
        {
            string status = r.Passed ? "PASS" : "FAIL";
            sb.Append($"  [{status}] {r.Name}");
            if (!r.Passed) sb.Append($" — {r.FailureMessage}");
            sb.AppendLine();
        }
        return sb.ToString();
    }
}
