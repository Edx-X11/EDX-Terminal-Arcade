// EDX Terminal Arcade for VRChat, by Maddie/Matta (E_DX). MIT licence: see LICENSE.md in the package.
// Minesweeper as a cartridge: the arrows move the cursor, A opens a square, B flags it. Your first square is never
// a mine. 10 x 8 squares, 12 mines; the score is your time in seconds, and lower is better.
using UdonSharp;
using UnityEngine;

namespace RBI.Arcade
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class EDXMines : EDXCartridge
    {
        private const int W = 10, H = 8, Count = 12, Cell = 6, Ox = 2, Oy = 13;
        private int[] _mines, _state;
        private int _cx, _cy, _frames;
        private bool _laid, _lost;

        public override void _Begin()
        {
            higherIsBetter = false;
            _mines = new int[W * H];
            _state = new int[W * H];
            _cx = W / 2; _cy = H / 2; _frames = 0;
            _laid = false; _lost = false;
            score = 0; over = false; scoreCounts = true;
        }

        public override void _Press(int button)
        {
            if (over) return;
            if (button == ButtonLeft) _cx = (_cx + W - 1) % W;
            else if (button == ButtonRight) _cx = (_cx + 1) % W;
            else if (button == ButtonUp) _cy = (_cy + H - 1) % H;
            else if (button == ButtonDown) _cy = (_cy + 1) % H;
            else if (button == ButtonB) MinesRules.ToggleFlag(_state, _cy * W + _cx);
            else if (button == ButtonA) Open(_cy * W + _cx);
        }

        private void Open(int cell)
        {
            if (!_laid)
            {
                int[] order = new int[W * H];
                for (int i = 0; i < order.Length; i++) order[i] = i;
                for (int i = order.Length - 1; i > 0; i--) { int j = Roll(0, i + 1); int t = order[i]; order[i] = order[j]; order[j] = t; }
                _mines = MinesRules.Lay(W, H, Count, cell, order);
                _laid = true;
            }
            if (!MinesRules.Reveal(_mines, _state, W, H, cell))
            {
                _lost = true;
                scoreCounts = false;
                for (int i = 0; i < _mines.Length; i++) if (_mines[i] == 1) _state[i] = MinesRules.Shown;
                _GameOver();
            }
            else if (MinesRules.Won(_mines, _state))
            {
                score = Mathf.Max(1, _frames / 30);
                _GameOver();
            }
        }

        public override void _Tick()
        {
            if (!over && _laid) _frames++;
            Draw();
        }

        private void Draw()
        {
            screen.Clear(screen.Palette(0));
            screen.Text(2, 3, "MINES " + (Count - MinesRules.Flags(_state)), screen.Palette(3));
            screen.Text(42, 3, (_frames / 30).ToString(), screen.Palette(11));
            int[] numberColours = { 0, 14, 6, 10, 8, 9, 7, 5, 11 };
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x, px = Ox + x * Cell, py = Oy + y * Cell;
                    if (_state[i] == MinesRules.Shown)
                    {
                        screen.Rect(px, py, Cell - 1, Cell - 1, screen.Palette(1));
                        if (_mines[i] == 1) screen.Rect(px + 1, py + 1, 3, 3, screen.Palette(10));
                        else
                        {
                            int n = MinesRules.Count(_mines, W, H, i);
                            if (n > 0) screen.Text(px + 1, py, n.ToString(), screen.Palette(numberColours[n]));
                        }
                    }
                    else
                    {
                        screen.Rect(px, py, Cell - 1, Cell - 1, screen.Palette(2));
                        if (_state[i] == MinesRules.Flagged) screen.Rect(px + 1, py + 1, 3, 3, screen.Palette(9));
                    }
                }
            if (!over) screen.Frame(Ox + _cx * Cell - 1, Oy + _cy * Cell - 1, Cell + 1, Cell + 1, screen.Palette(5));
            if (over) screen.TextCentred(Oy + H * Cell + 2, _lost ? "BOOM" : "CLEAR!", screen.Palette(_lost ? 10 : 6));
        }
    }
}
