// Tests for the Arcade Cabinet's rules, run as plain .NET in CI, against the spec/ files the Python arcade and the
// website are tested with.
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using RBI.Arcade;

internal static class Program
{
    private static int _checks, _failures;
    private static string _root;

    private static int Main(string[] args)
    {
        _root = Path.GetFullPath(args.Length > 0 ? args[0] : ".");
        Run("Codebreaker scores match spec/code-vectors.tsv", Codes);
        Run("Higher or lower matches spec/hilo-vectors.tsv", Hilo);
        Run("The original guess game's hints", Guess);
        Run("Valid codes, pegs and code making", Edges);
        Console.WriteLine();
        Console.WriteLine(_failures == 0 ? $"All {_checks} checks passed." : $"{_failures} of {_checks} checks FAILED.");
        return _failures == 0 ? 0 : 1;
    }

    private static void Run(string name, Action test)
    {
        int before = _checks, failedBefore = _failures;
        try { test(); }
        catch (Exception e) { Fail("crashed: " + e); }
        Console.WriteLine($"{(_failures == failedBefore ? "ok  " : "FAIL")} {name} ({_checks - before} checks)");
    }

    private static void Check(bool ok, string what) { _checks++; if (!ok) Fail(what); }
    private static void Equal<T>(T want, T got, string what) => Check(Equals(want, got), $"{what}: wanted {want}, got {got}");
    private static void Fail(string what) { _failures++; if (_failures <= 40) Console.WriteLine("  " + what); }

    private static string[][] Rows(string path) => File.ReadAllLines(Path.Combine(_root, path))
        .Where(l => l.Length > 0 && !l.StartsWith("#")).Select(l => l.Split('\t')).ToArray();

    private static void Codes()
    {
        var rows = Rows("spec/code-vectors.tsv");
        Check(rows.Length > 150, "spec/code-vectors.tsv has rows");
        foreach (var r in rows)
        {
            Equal(int.Parse(r[2], CultureInfo.InvariantCulture), ArcadeRules.Bulls(r[0], r[1]), $"bulls for {r[0]} {r[1]}");
            Equal(int.Parse(r[3], CultureInfo.InvariantCulture), ArcadeRules.Cows(r[0], r[1]), $"cows for {r[0]} {r[1]}");
            Check(ArcadeRules.ValidCode(r[0]) && ArcadeRules.ValidCode(r[1]), $"{r[0]} and {r[1]} are valid codes");
        }
    }

    private static void Hilo()
    {
        var rows = Rows("spec/hilo-vectors.tsv");
        Check(rows.Length == 72, "all 72 die pairs and calls");
        string[] names = { "wrong", "right", "tie" };
        foreach (var r in rows)
        {
            int a = int.Parse(r[0], CultureInfo.InvariantCulture), b = int.Parse(r[1], CultureInfo.InvariantCulture);
            int got = ArcadeRules.HiloCallNamed(a, b, r[2]);
            Equal(r[3], got >= 0 ? names[got] : "bad", $"{a} then {b}, called {r[2]}");
        }
        Equal(ArcadeRules.BadCall, ArcadeRules.HiloCallNamed(1, 2, "sideways"), "a bad call");
    }

    private static void Guess()
    {
        int[] want = { ArcadeRules.Outside, ArcadeRules.Low, ArcadeRules.Win, ArcadeRules.High, ArcadeRules.Outside };
        int[] n = { 0, 1, 3, 6, 7 };
        for (int i = 0; i < n.Length; i++) Equal(want[i], ArcadeRules.GuessHint(3, n[i]), "hint for " + n[i] + " when it's 3");
    }

    private static void Edges()
    {
        foreach (string bad in new[] { "1123", "123", "12345", "12a4", "١٢٣٤", "", null })
            Check(!ArcadeRules.ValidCode(bad), "not a code: " + bad);
        Equal("●●○·", ArcadeRules.Pegs(2, 1), "pegs");
        Equal("····", ArcadeRules.Pegs(0, 0), "no pegs");
        var rng = new Random(1836);
        for (int i = 0; i < 2000; i++)
        {
            int[] order = Enumerable.Range(0, 10).OrderBy(_ => rng.Next()).ToArray();
            string code = ArcadeRules.CodeFromOrder(order);
            Check(ArcadeRules.ValidCode(code), "a made code is valid: " + code);
            Equal(4, ArcadeRules.Bulls(code, code), "a code scores 4 bulls against itself");
            Equal(0, ArcadeRules.Cows(code, code), "and no cows");
        }
    }
}
