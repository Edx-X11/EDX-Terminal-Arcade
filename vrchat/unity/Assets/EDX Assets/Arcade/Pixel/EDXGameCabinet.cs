// EDX Terminal Arcade for VRChat, by Maddie/Matta (E_DX). MIT licence: see LICENSE.md in the package.
//
// A games machine: a pixel screen, a D-pad and A / B buttons, and a menu of cartridges (Tetris, Pong, Minesweeper,
// Mahjong solitaire, and any you make). Each player plays on their own screen, so action games never lag; the
// cabinet keeps a synced top 5 for each game that everyone sees, and each player's own best is saved with VRChat
// persistence. Make one with EDX Assets > Arcade > Create Game Cabinet.
//
// For your own scripts: listeners get _OnGameStart, _OnGameOver and _OnHighScore (a new entry in a top 5).
using UdonSharp;
using UnityEngine;
using VRC.SDK3.Persistence;
using VRC.SDKBase;
using VRC.Udon;
using RBI.Core;

namespace RBI.Arcade
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class EDXGameCabinet : UdonSharpBehaviour
    {
        public const int Table = 5, MaxGames = 8;

        [Header("Cabinet")]
        public EDXPixelScreen screen;
        [Tooltip("The games in the menu, in order (up to 8).")]
        public EDXCartridge[] cartridges;
        public string cabinetName = "EDX ARCADE";

        [Header("Events")]
        public UdonBehaviour[] listeners;
        public string gameStartEvent = "_OnGameStart";
        public string gameOverEvent = "_OnGameOver";
        public string highScoreEvent = "_OnHighScore";

        // The shared top 5 per game: [game * 5 + place]. Hidden in the Inspector because it's set in play.
        [UdonSynced] [HideInInspector] public string[] tableNames = new string[Table * MaxGames];
        [UdonSynced] [HideInInspector] public int[] tableScores = new int[Table * MaxGames];

        private int _menu;          // which game the menu points at
        private int _playing = -1;  // the game being played, or -1 in the menu
        private int _showTable = -1;
        private float _clock;
        private int _overTimer;
        private bool _restored;
        private int[] _bests;

        private void Start()
        {
            _bests = new int[MaxGames];
            if (screen != null) screen._Init();
            if (cartridges != null)
                for (int i = 0; i < cartridges.Length; i++)
                    if (cartridges[i] != null) { cartridges[i].screen = screen; cartridges[i].cabinet = this; }
            if (tableNames == null || tableNames.Length != Table * MaxGames) tableNames = new string[Table * MaxGames];
            if (tableScores == null || tableScores.Length != Table * MaxGames) tableScores = new int[Table * MaxGames];
        }

        private void Update()
        {
            if (screen == null) return;
            _clock += Time.deltaTime;
            if (_clock < 1f / 30f) return;
            _clock = Mathf.Min(_clock - 1f / 30f, 0.1f);
            if (_playing >= 0)
            {
                EDXCartridge cart = cartridges[_playing];
                cart._Tick();
                if (cart.over)
                {
                    DrawOverBanner(cart);
                    if (++_overTimer > 120) { _showTable = _playing; _playing = -1; }
                }
            }
            else if (_showTable >= 0) DrawTable(_showTable);
            else DrawMenu();
            screen._Present();
        }

        // ---------------------------------------------------------------- buttons

        public void _Up() { Press(EDXCartridge.ButtonUp); }
        public void _Down() { Press(EDXCartridge.ButtonDown); }
        public void _Left() { Press(EDXCartridge.ButtonLeft); }
        public void _Right() { Press(EDXCartridge.ButtonRight); }
        public void _A() { Press(EDXCartridge.ButtonA); }
        public void _B() { Press(EDXCartridge.ButtonB); }

        /// Leaves the game being played and goes back to the menu.
        public void _Menu()
        {
            _playing = -1;
            _showTable = -1;
        }

        private void Press(int button)
        {
            int count = Count();
            if (count == 0) return;
            if (_playing >= 0)
            {
                EDXCartridge cart = cartridges[_playing];
                if (cart.over) { if (button == EDXCartridge.ButtonA) StartGame(_playing); else if (button == EDXCartridge.ButtonB) _Menu(); return; }
                cart._Press(button);
                return;
            }
            if (_showTable >= 0) { _showTable = -1; return; }
            if (button == EDXCartridge.ButtonUp) _menu = (_menu + count - 1) % count;
            else if (button == EDXCartridge.ButtonDown) _menu = (_menu + 1) % count;
            else if (button == EDXCartridge.ButtonA) StartGame(_menu);
            else if (button == EDXCartridge.ButtonB) _showTable = _menu;
        }

        private void StartGame(int index)
        {
            EDXCartridge cart = cartridges[index];
            if (cart == null) return;
            cart.screen = screen;
            cart.cabinet = this;
            cart.over = false;
            _overTimer = 0;
            _playing = index;
            cart._Begin();
            EDXEvents.Send(listeners, gameStartEvent);
        }

        private int Count()
        {
            return cartridges == null ? 0 : Mathf.Min(cartridges.Length, MaxGames);
        }

        // ---------------------------------------------------------------- scores

        /// Called by a cartridge's _GameOver(): saves the player's best and offers the score to the table.
        public void _CartridgeOver(EDXCartridge cart)
        {
            int game = IndexOf(cart);
            EDXEvents.Send(listeners, gameOverEvent);
            if (game < 0 || !cart.scoreCounts || cart.score <= 0) return;
            int best = _bests[game];
            if (best == 0 || (cart.higherIsBetter ? cart.score > best : cart.score < best))
            {
                _bests[game] = cart.score;
                if (_restored) PlayerData.SetInt("edx-arcade." + cart.id, cart.score);
            }
            int place = Place(game, cart.score, cart.higherIsBetter);
            if (place >= Table) return;
            VRCPlayerApi me = Networking.LocalPlayer;
            if (me == null) return;
            if (!Networking.IsOwner(gameObject)) Networking.SetOwner(me, gameObject);
            int b = game * Table;
            for (int i = Table - 1; i > place; i--) { tableNames[b + i] = tableNames[b + i - 1]; tableScores[b + i] = tableScores[b + i - 1]; }
            tableNames[b + place] = me.displayName.Length > 16 ? me.displayName.Substring(0, 16) : me.displayName;
            tableScores[b + place] = cart.score;
            RequestSerialization();
            EDXEvents.Send(listeners, highScoreEvent);
        }

        /// Where a score would go in a game's table (0 is the top; 5 means it doesn't make it).
        public int Place(int game, int value, bool higherIsBetter)
        {
            int b = game * Table;
            for (int i = 0; i < Table; i++)
            {
                if (string.IsNullOrEmpty(tableNames[b + i])) return i;
                int s = tableScores[b + i];
                if (higherIsBetter ? value > s : value < s) return i;
            }
            return Table;
        }

        private int IndexOf(EDXCartridge cart)
        {
            for (int i = 0; i < Count(); i++) if (cartridges[i] == cart) return i;
            return -1;
        }

        public override void OnPlayerRestored(VRCPlayerApi player)
        {
            if (player == null || !player.isLocal) return;
            _restored = true;
            for (int i = 0; i < Count(); i++)
            {
                int v;
                if (cartridges[i] != null && PlayerData.TryGetInt(player, "edx-arcade." + cartridges[i].id, out v)) _bests[i] = v;
            }
        }

        // ---------------------------------------------------------------- drawing

        private void DrawMenu()
        {
            screen.Clear(screen.Palette(0));
            screen.TextCentred(3, cabinetName, screen.Palette(3));
            screen.Rect(4, 10, 56, 1, screen.Palette(2));
            int count = Count();
            for (int i = 0; i < count; i++)
            {
                if (cartridges[i] == null) continue;
                bool on = i == _menu;
                int y = 14 + i * 7;
                if (on) screen.Rect(2, y - 1, 60, 7, screen.Palette(1));
                screen.Text(5, y, (on ? ">" : " ") + cartridges[i].title, screen.Palette(on ? 5 : 11));
            }
            screen.TextCentred(57, "A PLAY  B SCORES", screen.Palette(2));
            if (count > 0 && _bests[_menu] > 0) screen.Text(4, 50, "BEST " + _bests[_menu], screen.Palette(6));
        }

        private void DrawTable(int game)
        {
            screen.Clear(screen.Palette(0));
            screen.TextCentred(3, cartridges[game].title, screen.Palette(3));
            screen.TextCentred(10, "TOP 5 HERE", screen.Palette(11));
            int b = game * Table;
            for (int i = 0; i < Table; i++)
            {
                int y = 19 + i * 7;
                string name = string.IsNullOrEmpty(tableNames[b + i]) ? "---" : tableNames[b + i];
                screen.Text(2, y, (i + 1) + " " + (name.Length > 9 ? name.Substring(0, 9) : name), screen.Palette(i == 0 ? 9 : 5));
                if (!string.IsNullOrEmpty(tableNames[b + i])) screen.Text(46, y, tableScores[b + i].ToString(), screen.Palette(3));
            }
            screen.Text(2, 56, "YOURS " + _bests[game], screen.Palette(6));
        }

        private void DrawOverBanner(EDXCartridge cart)
        {
            screen.Rect(4, 24, 56, 17, screen.Palette(1));
            screen.Frame(4, 24, 56, 17, screen.Palette(3));
            screen.TextCentred(27, cart.scoreCounts ? "SCORE " + cart.score : "GAME OVER", screen.Palette(5));
            screen.TextCentred(34, "A AGAIN B MENU", screen.Palette(11));
        }
    }
}
