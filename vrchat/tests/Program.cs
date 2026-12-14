// Tests for the Arcade Cabinet's rules, run as plain .NET in CI, against the spec/ files the Python arcade and the
// website are tested with.
using System;
using System.Globalization;
using System.IO;
using System.Collections.Generic;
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
        Run("Tetris: shapes turn true, and boards match Python", Tetris);
        Run("Minesweeper: safe first click, and reveals match Python", Mines);
        Run("Mahjong: every deal can be won", Mahjong);
        Run("Pong and the pixel font", PongAndFont);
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

    private static int[] Digits(string s) => s.Select(c => c - '0').ToArray();
    private static int I(string s) => int.Parse(s, CultureInfo.InvariantCulture);

    private static void Tetris()
    {
        for (int p = 0; p < TetrisRules.Pieces; p++)
            for (int r = 0; r < 4; r++)
            {
                int mask = TetrisRules.Mask(p, r);
                int cells = 0;
                for (int i = 0; i < 16; i++) cells += (mask >> i) & 1;
                Equal(4, cells, $"piece {p} turn {r} has four cells");
                // turning the shape a quarter clockwise gives the next turn's shape (up to where it sits in the box)
                Check(p == TetrisRules.O || SameShape(TurnClockwise(mask), TetrisRules.Mask(p, r + 1)), $"piece {p} turn {r} turns into turn {r + 1}");
            }
        foreach (var r in Rows("vrchat/tests/vectors/tetris.tsv"))
        {
            int[] board = Digits(r[0]);
            int piece = I(r[1]), x = I(r[2]), y = I(r[3]);
            bool fits = TetrisRules.Fits(board, piece, 0, x, y);
            Equal(r[4] == "1", fits, $"fits piece {piece} at {x},{y}");
            if (fits) Equal(I(r[5]), TetrisRules.DropDistance(board, piece, 0, x, y), $"drop for piece {piece} at {x},{y}");
            int[] copy = (int[])board.Clone();
            Equal(I(r[7]), TetrisRules.ClearLines(copy), "lines cleared");
            Equal(r[6], string.Concat(copy), "board after clearing");
        }
        // placing then clearing a full bottom row
        int[] b = new int[TetrisRules.Width * TetrisRules.Height];
        for (int i = 0; i < 6; i++) b[19 * 10 + i] = 1;
        Check(TetrisRules.Place(b, TetrisRules.I, 0, 6, 18), "an I piece lands on the bottom row");
        Equal(1, TetrisRules.ClearLines(b), "and clears it");
        Check(b.All(v => v == 0), "leaving an empty board");
        Check(!TetrisRules.Place(new int[200], TetrisRules.T, 0, 3, -2), "placing above the top is game over");
        int packed = TetrisRules.Rotate(new int[200], TetrisRules.I, 1, -2, 5, 1);
        Check(packed >= 0 && TetrisRules.Fits(new int[200], TetrisRules.I, 2, TetrisRules.UnpackX(packed), TetrisRules.UnpackY(packed)), "an I against the left wall kicks out to turn");
        Equal(1200 * 3, TetrisRules.LinePoints(4, 2), "four lines at level 2");
        Check(TetrisRules.DropFrames(0) > TetrisRules.DropFrames(10) && TetrisRules.DropFrames(99) == 3, "it speeds up and stops at 3");
    }

    private static int TurnClockwise(int mask)
    {
        int o = 0;
        for (int y = 0; y < 4; y++) for (int x = 0; x < 4; x++)
            if (TetrisRules.Filled(mask, x, y)) o |= 1 << (15 - (x * 4 + (3 - y)));   // (x, y) -> (3 - y, x)
        return o;
    }

    private static bool SameShape(int a, int b)
    {
        string Norm(int m)
        {
            var cells = new List<(int, int)>();
            for (int y = 0; y < 4; y++) for (int x = 0; x < 4; x++) if (TetrisRules.Filled(m, x, y)) cells.Add((x, y));
            int mx = cells.Min(c => c.Item1), my = cells.Min(c => c.Item2);
            return string.Join(";", cells.Select(c => (c.Item1 - mx) + "," + (c.Item2 - my)).OrderBy(v => v));
        }
        return Norm(a) == Norm(b);
    }

    private static void Mines()
    {
        foreach (var r in Rows("vrchat/tests/vectors/mines.tsv"))
        {
            int w = I(r[0]), h = I(r[1]), cell = I(r[3]);
            int[] mines = Digits(r[2]), state = new int[w * h];
            bool safe = MinesRules.Reveal(mines, state, w, h, cell);
            Equal(r[5] == "0", safe, $"reveal {cell} on {w}x{h}");
            Equal(r[4], string.Concat(state.Select(v => v == MinesRules.Shown ? '1' : '0')), $"what shows after {cell} on {w}x{h}");
        }
        var rng = new Random(9);
        for (int t = 0; t < 500; t++)
        {
            int w = rng.Next(5, 17), h = rng.Next(5, 13), count = rng.Next(1, w * h - 9), first = rng.Next(w * h);
            int[] order = Enumerable.Range(0, w * h).OrderBy(_ => rng.Next()).ToArray();
            int[] mines = MinesRules.Lay(w, h, count, first, order);
            Equal(count, mines.Sum(), $"{count} mines laid on {w}x{h}");
            int fx = first % w, fy = first / w;
            bool clearAround = true;
            for (int i = 0; i < mines.Length; i++) if (mines[i] == 1 && Math.Abs(i % w - fx) <= 1 && Math.Abs(i / w - fy) <= 1) clearAround = false;
            Check(clearAround, "the first click and its neighbours are never mines");
            int[] state = new int[w * h];
            Check(MinesRules.Reveal(mines, state, w, h, first) && MinesRules.Count(mines, w, h, first) == 0, "the first click opens an area");
        }
        int[] st = new int[4];
        MinesRules.ToggleFlag(st, 2);
        Equal(1, MinesRules.Flags(st), "a flag");
        Check(MinesRules.Reveal(new[] { 1, 0, 0, 0 }, st, 2, 2, 2), "a flagged cell isn't opened");
        Check(MinesRules.Won(new[] { 1, 0 }, new[] { 0, 1 }) && !MinesRules.Won(new[] { 1, 0 }, new[] { 0, 0 }), "winning");
    }

    private static void Mahjong()
    {
        int[] xs = MahjongRules.Xs(), ys = MahjongRules.Ys(), zs = MahjongRules.Zs();
        Equal(36, xs.Length, "36 tiles");
        Equal(36, xs.Select((x, i) => (x, ys[i], zs[i])).Distinct().Count(), "every tile has its own place");
        var rng = new Random(77);
        int dealt = 0, tries = 0;
        while (dealt < 60 && tries < 2000)
        {
            tries++;
            int[] faces = new int[36], picks = Enumerable.Range(0, 60).Select(_ => rng.Next(0, 1000000)).ToArray();
            if (!MahjongRules.Deal(faces, picks)) continue;
            dealt++;
            Check(Enumerable.Range(0, 18).All(f => faces.Count(v => v == f) == 2), "two tiles of each face");
            int[] present = Enumerable.Repeat(1, 36).ToArray();
            Check(Solve(faces, present, xs, ys, zs, new HashSet<long>()), "the deal can be won");
        }
        Check(dealt == 60, $"60 deals in {tries} tries");
        int[] all = Enumerable.Repeat(1, 36).ToArray();
        Check(!MahjongRules.IsFree(all, 0 + 7, xs, ys, zs), "a tile with neighbours on both sides isn't free");
        Check(MahjongRules.IsFree(all, 0, xs, ys, zs), "a corner tile is free");
    }

    private static bool Solve(int[] faces, int[] present, int[] xs, int[] ys, int[] zs, HashSet<long> dead)
    {
        long key = 0;
        for (int i = 0; i < 36; i++) if (present[i] == 1) key |= 1L << i;
        if (key == 0) return true;
        if (dead.Contains(key)) return false;
        var free = Enumerable.Range(0, 36).Where(i => MahjongRules.IsFree(present, i, xs, ys, zs)).ToList();
        foreach (int a in free)
            foreach (int b in free)
            {
                if (b <= a || faces[a] != faces[b]) continue;
                present[a] = present[b] = 0;
                bool ok = Solve(faces, present, xs, ys, zs, dead);
                present[a] = present[b] = 1;
                if (ok) return true;
            }
        dead.Add(key);
        return false;
    }

    private static void PongAndFont()
    {
        Check(PongRules.Deflect(0f, 0f, 2f) < 0f && PongRules.Deflect(PongRules.Paddle - PongRules.Ball, 0f, 2f) > 0f, "hits near the top go up, near the bottom go down");
        Check(Math.Abs(PongRules.Deflect(PongRules.Paddle / 2f - PongRules.Ball / 2f, 0f, 2f)) < 1e-5f, "a hit in the middle goes straight");
        float vy = -1f;
        Equal(1f, PongRules.BounceWalls(-1f, ref vy), "bounces off the top");
        Equal(1f, vy, "and turns round");
        Check(PongRules.HitsPaddle(PongRules.PaddleX, 5f, PongRules.PaddleX, 0f) && !PongRules.HitsPaddle(30f, 5f, PongRules.PaddleX, 0f), "paddle hits");
        Check(PongRules.ComputerMove(0f, 40f, 1f, 1f) == 1f, "the computer moves at most its step");
        Equal(0f, PongRules.ClampPaddle(-5f), "paddles stay on the court");

        foreach (char c in "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789")
            Check(PixelFont.Glyph(c) != 0, "a glyph for " + c);
        Equal(PixelFont.Glyph('A'), PixelFont.Glyph('a'), "lower case is drawn as capitals");
        Equal(0, PixelFont.Glyph(' '), "space is blank");
        var glyphs = PixelFont.Chars.Select(PixelFont.Glyph).ToList();
        Equal(glyphs.Count, glyphs.Distinct().Count(), "every character looks different");
        Equal(11, PixelFont.Width("ABC"), "text width");
    }
}
