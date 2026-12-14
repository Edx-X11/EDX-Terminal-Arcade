// EDX Terminal Arcade for VRChat, by Maddie/Matta (E_DX). MIT licence: see LICENSE.md in the package.
// Minesweeper rules for UdonSharp, kept free of Unity so CI tests them. Cells are numbered row by row.
// mines[i] is 1 for a mine; state[i] is Hidden, Shown or Flagged.

namespace RBI.Arcade
{
    public static class MinesRules
    {
        public const int Hidden = 0, Shown = 1, Flagged = 2;

        /// Lays the mines after the first click, so the first cell and its neighbours are always safe.
        /// order is the cells in a random order (a shuffle of 0 .. width * height - 1); mines take the first allowed ones.
        public static int[] Lay(int width, int height, int count, int firstCell, int[] order)
        {
            int[] mines = new int[width * height];
            int fx = firstCell % width, fy = firstCell / width;
            int placed = 0;
            for (int k = 0; k < order.Length && placed < count; k++)
            {
                int c = order[k];
                int dx = c % width - fx, dy = c / width - fy;
                if (dx >= -1 && dx <= 1 && dy >= -1 && dy <= 1) continue;
                mines[c] = 1;
                placed++;
            }
            return mines;
        }

        /// Mines next to the cell (0 to 8).
        public static int Count(int[] mines, int width, int height, int cell)
        {
            int x = cell % width, y = cell / width, n = 0;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    int nx = x + dx, ny = y + dy;
                    if (nx >= 0 && nx < width && ny >= 0 && ny < height && mines[ny * width + nx] == 1) n++;
                }
            return n;
        }

        /// Shows a cell. A cell with no neighbouring mines also shows its neighbours, spreading (with a stack, not
        /// recursion). Returns false if the cell was a mine. Flagged cells are left alone.
        public static bool Reveal(int[] mines, int[] state, int width, int height, int cell)
        {
            if (state[cell] != Hidden) return true;
            if (mines[cell] == 1) { state[cell] = Shown; return false; }
            int[] stack = new int[width * height];
            int top = 0;
            stack[top++] = cell;
            state[cell] = Shown;
            while (top > 0)
            {
                int c = stack[--top];
                if (Count(mines, width, height, c) != 0) continue;
                int x = c % width, y = c / width;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = x + dx, ny = y + dy;
                        if (nx < 0 || nx >= width || ny < 0 || ny >= height) continue;
                        int n = ny * width + nx;
                        if (state[n] != Hidden || mines[n] == 1) continue;
                        state[n] = Shown;
                        stack[top++] = n;
                    }
            }
            return true;
        }

        /// Flags or unflags a hidden cell.
        public static void ToggleFlag(int[] state, int cell)
        {
            if (state[cell] == Hidden) state[cell] = Flagged;
            else if (state[cell] == Flagged) state[cell] = Hidden;
        }

        /// Won when every cell without a mine is shown.
        public static bool Won(int[] mines, int[] state)
        {
            for (int i = 0; i < mines.Length; i++) if (mines[i] == 0 && state[i] != Shown) return false;
            return true;
        }

        public static int Flags(int[] state)
        {
            int n = 0;
            for (int i = 0; i < state.Length; i++) if (state[i] == Flagged) n++;
            return n;
        }
    }
}
