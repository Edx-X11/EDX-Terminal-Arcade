// EDX Terminal Arcade for VRChat, by Maddie/Matta (E_DX). MIT licence: see LICENSE.md in the package.
// Tetris rules for UdonSharp, kept free of Unity so CI tests them: the seven pieces and their four rotations,
// collision, placing, clearing lines, wall kicks, scoring and speed. The board is int[Width * Height], row 0 at the
// top; 0 is empty, 1 to 7 is a piece's colour. A piece sits in a 4 x 4 box whose top-left corner is (x, y).

namespace RBI.Arcade
{
    public static class TetrisRules
    {
        public const int Width = 10, Height = 20, Pieces = 7;
        public const int I = 0, O = 1, T = 2, S = 3, Z = 4, J = 5, L = 6;

        /// The piece's 4 x 4 box as 16 bits, top row first, the left cell in the highest bit.
        public static int Mask(int piece, int rotation)
        {
            int[] masks = {
                0x0F00, 0x2222, 0x00F0, 0x4444,   // I
                0x6600, 0x6600, 0x6600, 0x6600,   // O
                0x4E00, 0x4640, 0x0E40, 0x4C40,   // T
                0x6C00, 0x4620, 0x06C0, 0x8C40,   // S
                0xC600, 0x2640, 0x0C60, 0x4C80,   // Z
                0x8E00, 0x6440, 0x0E20, 0x44C0,   // J
                0x2E00, 0x4460, 0x0E80, 0xC440    // L
            };
            return masks[piece * 4 + (rotation & 3)];
        }

        public static bool Filled(int mask, int cx, int cy)
        {
            return ((mask >> (15 - (cy * 4 + cx))) & 1) == 1;
        }

        /// Whether the piece fits at (x, y): inside the walls and floor, and over nothing. Above the top is allowed.
        public static bool Fits(int[] board, int piece, int rotation, int x, int y)
        {
            int mask = Mask(piece, rotation);
            for (int cy = 0; cy < 4; cy++)
                for (int cx = 0; cx < 4; cx++)
                {
                    if (!Filled(mask, cx, cy)) continue;
                    int bx = x + cx, by = y + cy;
                    if (bx < 0 || bx >= Width || by >= Height) return false;
                    if (by >= 0 && board[by * Width + bx] != 0) return false;
                }
            return true;
        }

        /// Writes the piece into the board (as piece + 1). Returns false if any of it is above the top: game over.
        public static bool Place(int[] board, int piece, int rotation, int x, int y)
        {
            int mask = Mask(piece, rotation);
            bool inside = true;
            for (int cy = 0; cy < 4; cy++)
                for (int cx = 0; cx < 4; cx++)
                {
                    if (!Filled(mask, cx, cy)) continue;
                    int by = y + cy;
                    if (by < 0) { inside = false; continue; }
                    board[by * Width + x + cx] = piece + 1;
                }
            return inside;
        }

        /// Removes full rows, drops the rest down, and returns how many went.
        public static int ClearLines(int[] board)
        {
            int cleared = 0;
            int write = Height - 1;
            for (int read = Height - 1; read >= 0; read--)
            {
                bool full = true;
                for (int x = 0; x < Width; x++) if (board[read * Width + x] == 0) { full = false; break; }
                if (full) { cleared++; continue; }
                if (write != read) for (int x = 0; x < Width; x++) board[write * Width + x] = board[read * Width + x];
                write--;
            }
            for (int y = write; y >= 0; y--) for (int x = 0; x < Width; x++) board[y * Width + x] = 0;
            return cleared;
        }

        /// Turns the piece (direction 1 clockwise, -1 anticlockwise), nudging it sideways or up if the plain turn is
        /// blocked. Returns the x and y it ends at packed as x * 100 + (y + 50), or -1 if it can't turn.
        public static int Rotate(int[] board, int piece, int rotation, int x, int y, int direction)
        {
            int next = (rotation + (direction > 0 ? 1 : 3)) & 3;
            int[] kicks = { 0, 0, -1, 0, 1, 0, -2, 0, 2, 0, 0, -1 };
            for (int k = 0; k < kicks.Length; k += 2)
            {
                int nx = x + kicks[k], ny = y + kicks[k + 1];
                if (Fits(board, piece, next, nx, ny)) return (nx + 10) * 100 + (ny + 50);
            }
            return -1;
        }

        public static int UnpackX(int packed) { return packed / 100 - 10; }
        public static int UnpackY(int packed) { return packed % 100 - 50; }

        /// How far the piece would fall from (x, y): for the drop shadow and hard drop.
        public static int DropDistance(int[] board, int piece, int rotation, int x, int y)
        {
            int d = 0;
            while (Fits(board, piece, rotation, x, y + d + 1)) d++;
            return d;
        }

        /// Points for clearing lines at a level (the classic table: 40, 100, 300, 1200, times level + 1).
        public static int LinePoints(int lines, int level)
        {
            int[] table = { 0, 40, 100, 300, 1200 };
            return table[lines < 0 ? 0 : (lines > 4 ? 4 : lines)] * (level + 1);
        }

        /// Frames (at 60 a second) between drops at a level: quicker each level, down to 3.
        public static int DropFrames(int level)
        {
            int[] table = { 48, 43, 38, 33, 28, 23, 18, 13, 8, 6, 5, 5, 5, 4, 4, 4, 3 };
            return table[level < 0 ? 0 : (level >= table.Length ? table.Length - 1 : level)];
        }

        /// Level from lines cleared: one level every 10 lines, starting from startLevel.
        public static int Level(int lines, int startLevel)
        {
            return startLevel + lines / 10;
        }
    }
}
