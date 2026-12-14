// EDX Terminal Arcade for VRChat, by Maddie/Matta (E_DX). MIT licence: see LICENSE.md in the package.
// Tetris as a cartridge: LEFT and RIGHT move, UP or A turns, DOWN drops one row, B drops all the way.
// Seven-piece bags (each piece once per seven), a shadow of where the piece will land, levels every 10 lines.
using UdonSharp;
using UnityEngine;

namespace RBI.Arcade
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class EDXTetris : EDXCartridge
    {
        private int[] _board;
        private int[] _bag;
        private int _bagIndex;
        private int _piece, _rotation, _x, _y, _next;
        private int _lines, _level, _timer;

        public override void _Begin()
        {
            _board = new int[TetrisRules.Width * TetrisRules.Height];
            _bag = new int[7];
            _bagIndex = 7;
            _lines = 0; _level = 0; _timer = 0;
            score = 0; over = false; scoreCounts = true;
            _next = NextFromBag();
            Spawn();
        }

        private int NextFromBag()
        {
            if (_bagIndex >= 7)
            {
                for (int i = 0; i < 7; i++) _bag[i] = i;
                for (int i = 6; i > 0; i--) { int j = Roll(0, i + 1); int t = _bag[i]; _bag[i] = _bag[j]; _bag[j] = t; }
                _bagIndex = 0;
            }
            return _bag[_bagIndex++];
        }

        private void Spawn()
        {
            _piece = _next;
            _next = NextFromBag();
            _rotation = 0;
            _x = 3;
            _y = -1;
            if (!TetrisRules.Fits(_board, _piece, _rotation, _x, _y)) _GameOver();
        }

        private void Lock()
        {
            if (!TetrisRules.Place(_board, _piece, _rotation, _x, _y)) { _GameOver(); return; }
            int cleared = TetrisRules.ClearLines(_board);
            score += TetrisRules.LinePoints(cleared, _level);
            _lines += cleared;
            _level = TetrisRules.Level(_lines, 0);
            Spawn();
        }

        public override void _Press(int button)
        {
            if (over) return;
            if (button == ButtonLeft || button == ButtonRight)
            {
                int dx = button == ButtonLeft ? -1 : 1;
                if (TetrisRules.Fits(_board, _piece, _rotation, _x + dx, _y)) _x += dx;
            }
            else if (button == ButtonUp || button == ButtonA)
            {
                int packed = TetrisRules.Rotate(_board, _piece, _rotation, _x, _y, 1);
                if (packed >= 0) { _rotation = (_rotation + 1) & 3; _x = TetrisRules.UnpackX(packed); _y = TetrisRules.UnpackY(packed); }
            }
            else if (button == ButtonDown)
            {
                if (TetrisRules.Fits(_board, _piece, _rotation, _x, _y + 1)) { _y++; score += 1; } else Lock();
            }
            else if (button == ButtonB)
            {
                int d = TetrisRules.DropDistance(_board, _piece, _rotation, _x, _y);
                _y += d;
                score += 2 * d;
                Lock();
            }
        }

        public override void _Tick()
        {
            if (!over)
            {
                _timer++;
                if (_timer * 2 >= TetrisRules.DropFrames(_level))   // the table is in 60ths of a second; this ticks 30 a second
                {
                    _timer = 0;
                    if (TetrisRules.Fits(_board, _piece, _rotation, _x, _y + 1)) _y++; else Lock();
                }
            }
            Draw();
        }

        private void Draw()
        {
            screen.Clear(screen.Palette(0));
            int ox = 2, oy = 2, cell = 3;
            screen.Frame(ox - 1, oy - 1, TetrisRules.Width * cell + 2, TetrisRules.Height * cell + 2, screen.Palette(2));
            for (int y = 0; y < TetrisRules.Height; y++)
                for (int x = 0; x < TetrisRules.Width; x++)
                {
                    int v = _board[y * TetrisRules.Width + x];
                    if (v != 0) screen.Rect(ox + x * cell, oy + y * cell, cell, cell, screen.Palette(Colour(v - 1)));
                }
            if (!over)
            {
                int drop = TetrisRules.DropDistance(_board, _piece, _rotation, _x, _y);
                DrawPiece(ox, oy, cell, _piece, _rotation, _x, _y + drop, screen.Palette(2));
                DrawPiece(ox, oy, cell, _piece, _rotation, _x, _y, screen.Palette(Colour(_piece)));
            }
            screen.Text(36, 2, "NEXT", screen.Palette(11));
            DrawPiece(36, 9, 3, _next, 0, 0, 0, screen.Palette(Colour(_next)));
            screen.Text(36, 24, "SCORE", screen.Palette(11));
            screen.Text(36, 31, score.ToString(), screen.Palette(5));
            screen.Text(36, 40, "LINES", screen.Palette(11));
            screen.Text(36, 47, _lines.ToString(), screen.Palette(5));
            screen.Text(36, 56, "LV " + _level, screen.Palette(3));
        }

        private void DrawPiece(int ox, int oy, int cell, int piece, int rotation, int x, int y, Color32 c)
        {
            int mask = TetrisRules.Mask(piece, rotation);
            for (int cy = 0; cy < 4; cy++)
                for (int cx = 0; cx < 4; cx++)
                    if (TetrisRules.Filled(mask, cx, cy) && y + cy >= 0) screen.Rect(ox + (x + cx) * cell, oy + (y + cy) * cell, cell, cell, c);
        }

        private int Colour(int piece)
        {
            int[] colours = { 7, 9, 8, 6, 10, 14, 3 };
            return colours[piece];
        }
    }
}
