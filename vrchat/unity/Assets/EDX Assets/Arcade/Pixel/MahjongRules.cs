// EDX Terminal Arcade for VRChat, by Maddie/Matta (E_DX). MIT licence: see LICENSE.md in the package.
// Mahjong solitaire rules for UdonSharp, kept free of Unity so CI tests them. A 36-tile pyramid: a 6 x 4 floor,
// 4 x 2 on it, and 2 x 2 on top. A tile is free when nothing sits on it and one of its long sides (left or right)
// is open. Match two free tiles with the same face to clear them; clear all 36 to win.
// Deals are always solvable: faces are handed out along a winning order of play, found before the deal.

namespace RBI.Arcade
{
    public static class MahjongRules
    {
        public const int Tiles = 36, Faces = 18;

        public static int[] Xs() { int[] v = new int[Tiles]; Layout(v, 0); return v; }
        public static int[] Ys() { int[] v = new int[Tiles]; Layout(v, 1); return v; }
        public static int[] Zs() { int[] v = new int[Tiles]; Layout(v, 2); return v; }

        private static void Layout(int[] into, int which)
        {
            int i = 0;
            for (int z = 0; z < 3; z++)
            {
                int w = z == 0 ? 6 : (z == 1 ? 4 : 2), h = z == 0 ? 4 : 2;
                int x0 = (6 - w) / 2, y0 = z == 0 ? 0 : 1;
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        into[i] = which == 0 ? x0 + x : (which == 1 ? y0 + y : z);
                        i++;
                    }
            }
        }

        /// Whether tile i is free among the tiles still present (present[j] is 1 for a tile still on the table).
        public static bool IsFree(int[] present, int i, int[] xs, int[] ys, int[] zs)
        {
            if (present[i] == 0) return false;
            bool left = false, right = false;
            for (int j = 0; j < Tiles; j++)
            {
                if (j == i || present[j] == 0) continue;
                if (zs[j] == zs[i] + 1 && xs[j] == xs[i] && ys[j] == ys[i]) return false;   // covered
                if (zs[j] == zs[i] && ys[j] == ys[i])
                {
                    if (xs[j] == xs[i] - 1) left = true;
                    if (xs[j] == xs[i] + 1) right = true;
                }
            }
            return !(left && right);
        }

        /// Gives every tile a face (0 to 17, two of each) so the game can be won: it removes free pairs from the full
        /// pyramid one by one and gives each pair a face, so that order of play always works. picks are random whole numbers
        /// (at least 54, any size); returns false if it got stuck, then try again with new picks.
        public static bool Deal(int[] faces, int[] picks)
        {
            int[] xs = Xs(), ys = Ys(), zs = Zs();
            int[] present = new int[Tiles];
            for (int i = 0; i < Tiles; i++) present[i] = 1;
            // which face goes with which removed pair: a shuffle of 0..17 from the first 18 picks
            int[] faceOrder = new int[Faces];
            for (int i = 0; i < Faces; i++) faceOrder[i] = i;
            for (int i = Faces - 1; i > 0; i--)
            {
                int j = Mod(picks[i], i + 1);
                int t = faceOrder[i]; faceOrder[i] = faceOrder[j]; faceOrder[j] = t;
            }
            int[] free = new int[Tiles];
            for (int pair = 0; pair < Faces; pair++)
            {
                int n = 0;
                for (int i = 0; i < Tiles; i++) if (IsFree(present, i, xs, ys, zs)) free[n++] = i;
                if (n < 2) return false;
                int a = Mod(picks[Faces + pair * 2], n);
                int b = Mod(picks[Faces + pair * 2 + 1], n - 1);
                if (b >= a) b++;
                int ta = free[a], tb = free[b];
                // removing both must not depend on one freeing the other: check b is free once a is gone too
                present[ta] = 0;
                bool stillFree = IsFree(present, tb, xs, ys, zs);
                present[ta] = 1;
                if (!stillFree) return false;
                faces[ta] = faceOrder[pair];
                faces[tb] = faceOrder[pair];
                present[ta] = 0;
                present[tb] = 0;
            }
            return true;
        }

        /// Whether tiles a and b can be matched now.
        public static bool CanMatch(int[] faces, int[] present, int a, int b, int[] xs, int[] ys, int[] zs)
        {
            return a != b && present[a] == 1 && present[b] == 1 && faces[a] == faces[b]
                && IsFree(present, a, xs, ys, zs) && IsFree(present, b, xs, ys, zs);
        }

        /// A pair that can be matched now, packed as a * 100 + b, or -1 if there is none.
        public static int Hint(int[] faces, int[] present, int[] xs, int[] ys, int[] zs)
        {
            for (int a = 0; a < Tiles; a++)
            {
                if (!IsFree(present, a, xs, ys, zs)) continue;
                for (int b = a + 1; b < Tiles; b++)
                    if (faces[b] == faces[a] && IsFree(present, b, xs, ys, zs)) return a * 100 + b;
            }
            return -1;
        }

        public static int Left(int[] present)
        {
            int n = 0;
            for (int i = 0; i < Tiles; i++) n += present[i];
            return n;
        }

        private static int Mod(int v, int n)
        {
            int m = v % n;
            return m < 0 ? m + n : m;
        }
    }
}
