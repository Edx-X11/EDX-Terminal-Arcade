// EDX Terminal Arcade for VRChat, by Maddie/Matta (E_DX). MIT licence: see LICENSE.md in the package.
//
// An arcade cabinet with a terminal screen and a keypad: the original EDX number game (guess), higher or lower
// with a die (hilo) and a codebreaker (code), the same rules as the terminal and arcade.etworks.xyz. The room
// plays one shared game: anyone can press the keys, everyone sees the same screen, late joiners included.
// Each player's bests are kept with VRChat persistence, under the same names as the terminal app's scores.
// Make one with EDX Assets > Arcade > Create Arcade Cabinet.
//
// For your own scripts: cabinet.mode (0 menu, 1 guess, 2 hilo, 3 code) and cabinet.streak, and listeners get
// _OnGameStart, _OnWin and _OnGameOver on every player.
using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDK3.Persistence;
using VRC.SDKBase;
using VRC.Udon;
using RBI.Core;

namespace RBI.Arcade
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class EDXArcadeCabinet : UdonSharpBehaviour
    {
        public const int Menu = 0, Guess = 1, Hilo = 2, Code = 3;
        private const int Lines = 11;

        [Header("Screen")]
        public Text screenText;
        public Text promptText;
        public Text bestsText;

        [Header("Events")]
        public UdonBehaviour[] listeners;
        public string gameStartEvent = "_OnGameStart";
        public string winEvent = "_OnWin";
        public string gameOverEvent = "_OnGameOver";

        // Synced game state: hidden in the Inspector because it's set in play. Public so other scripts can read it.
        [UdonSynced] [HideInInspector] public int mode;
        [UdonSynced] [HideInInspector] public int secret;            // guess: 1 to 6
        [UdonSynced] [HideInInspector] public string secretCode = "";
        [UdonSynced] [HideInInspector] public int die;
        [UdonSynced] [HideInInspector] public int streak;
        [UdonSynced] [HideInInspector] public int tries;
        [UdonSynced] [HideInInspector] public string input = "";
        [UdonSynced] [HideInInspector] public string screen = "";
        [UdonSynced] [HideInInspector] public int lastEvent;         // 0 none, 1 start, 2 win, 3 game over
        [UdonSynced] [HideInInspector] public int revision;

        private int _seenRevision = -1;
        private bool _baselined;
        private bool _restored;
        private int _guessWins, _hiloStreak, _codeTries;

        private void Start()
        {
            if (Networking.IsOwner(gameObject))
            {
                if (screen.Length == 0)
                {
                    ShowMenu();
                    revision++;
                    RequestSerialization();   // late joiners get the menu too
                }
                _baselined = true;
                _seenRevision = revision;
            }
            Draw();
        }

        // ---------------------------------------------------------------- keys

        public void _Guess() { Begin(); StartGuess(); Commit(); }
        public void _Hilo() { Begin(); StartHilo(); Commit(); }
        public void _Code() { Begin(); StartCode(); Commit(); }
        public void _Menu() { Begin(); ShowMenu(); Commit(); }

        public void _K0() { Digit(0); }
        public void _K1() { Digit(1); }
        public void _K2() { Digit(2); }
        public void _K3() { Digit(3); }
        public void _K4() { Digit(4); }
        public void _K5() { Digit(5); }
        public void _K6() { Digit(6); }
        public void _K7() { Digit(7); }
        public void _K8() { Digit(8); }
        public void _K9() { Digit(9); }

        public void _Higher() { Call(true); }
        public void _Lower() { Call(false); }

        public void _Back()
        {
            if (mode != Code || input.Length == 0) return;
            Begin();
            input = input.Substring(0, input.Length - 1);
            Commit();
        }

        public void _Enter()
        {
            if (mode != Code) return;
            Begin();
            if (!ArcadeRules.ValidCode(input))
            {
                Say("Four different digits, like 4071.");
                input = "";
                Commit();
                return;
            }
            tries++;
            int bulls = ArcadeRules.Bulls(secretCode, input), cows = ArcadeRules.Cows(secretCode, input);
            if (bulls == ArcadeRules.CodeLength)
            {
                bool best = SaveBest("edx-arcade.code_tries", tries, true);
                Say(input + "  " + ArcadeRules.Pegs(bulls, cows) + "   Cracked it in " + tries + "!" + (best ? " A new best!" : ""));
                Say("Press CODE to play again, or MENU.");
                End(true);
            }
            else
            {
                Say(input + "  " + ArcadeRules.Pegs(bulls, cows) + "   " + bulls + (bulls == 1 ? " bull, " : " bulls, ") + cows + (cows == 1 ? " cow" : " cows"));
                if (tries >= ArcadeRules.CodeTries)
                {
                    Say("Out of tries. The code was " + secretCode + ".");
                    End(false);
                }
            }
            input = "";
            Commit();
        }

        // ---------------------------------------------------------------- games

        private void ShowMenu()
        {
            mode = Menu;
            screen = "";
            Say("EDX TERMINAL ARCADE");
            Say("");
            Say("GUESS   the original: 1 to 6, three attempts");
            Say("HI-LO   higher or lower with a die, for a streak");
            Say("CODE    crack four different digits in ten tries");
            Say("");
            Say("Pick a game. Anyone can press the keys.");
            lastEvent = 0;
        }

        private void StartGuess()
        {
            mode = Guess;
            secret = Random.Range(ArcadeRules.GuessLow, ArcadeRules.GuessHigh + 1);
            tries = 0;
            screen = "";
            Say("*****************************************");
            Say("*          Welcome to EDX'S             *");
            Say("*         Terminal Number Game          *");
            Say("*****************************************");
            Say("You have 3 attempts to guess the correct number between 1 and 6.");
            lastEvent = 1;
        }

        private void StartHilo()
        {
            mode = Hilo;
            die = Random.Range(1, 7);
            streak = 0;
            screen = "";
            Say("HIGHER OR LOWER: will the next roll be higher or lower? A tie is safe.");
            Say("The die shows " + die + ".   streak 0");
            lastEvent = 1;
        }

        private void StartCode()
        {
            mode = Code;
            int[] digits = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 };
            for (int i = digits.Length - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                int t = digits[i]; digits[i] = digits[j]; digits[j] = t;
            }
            secretCode = ArcadeRules.CodeFromOrder(digits);
            tries = 0;
            input = "";
            screen = "";
            Say("CODEBREAKER: four different digits. ● right place, ○ wrong place.");
            Say("Type 4 digits, then ENTER. 10 tries.");
            lastEvent = 1;
        }

        private void Digit(int d)
        {
            if (mode == Guess)
            {
                Begin();
                int hint = ArcadeRules.GuessHint(secret, d);
                if (hint == ArcadeRules.Outside) { Say("Please enter a number between 1 and 6."); Commit(); return; }
                tries++;
                Say("Attempt " + tries + ": " + d);
                if (hint == ArcadeRules.Win)
                {
                    int wins = _guessWins + 1;
                    SaveBest("edx-arcade.guess_wins", wins, false);
                    Say("Congratulations! You guessed correctly!");
                    Say("Press GUESS to play again, or MENU.");
                    End(true);
                }
                else if (tries >= ArcadeRules.GuessTries)
                {
                    Say("Sorry, you've used all your attempts. The number was " + secret);
                    End(false);
                }
                else
                {
                    Say(hint == ArcadeRules.High ? "Your guess is too high." : "Your guess is too low.");
                }
                Commit();
            }
            else if (mode == Code)
            {
                if (input.Length >= ArcadeRules.CodeLength) return;
                Begin();
                input += d.ToString();
                Commit();
            }
        }

        private void Call(bool higher)
        {
            if (mode != Hilo || lastEvent == 3) return;
            Begin();
            int next = Random.Range(1, 7);
            int r = ArcadeRules.HiloCall(die, next, higher);
            if (r == ArcadeRules.Right)
            {
                streak++;
                Say((higher ? "Higher" : "Lower") + ": rolled " + next + ", right!   streak " + streak);
            }
            else if (r == ArcadeRules.Tie)
            {
                Say((higher ? "Higher" : "Lower") + ": rolled " + next + ", a tie: safe.   streak " + streak);
            }
            else
            {
                bool best = SaveBest("edx-arcade.hilo_streak", streak, false);
                Say((higher ? "Higher" : "Lower") + ": rolled " + next + ", wrong.");
                Say("Run over: a streak of " + streak + "." + (best && streak > 0 ? " A new best!" : "") + " Press HI-LO to go again.");
                lastEvent = 3;   // the run is over; HI-LO starts a new one
            }
            die = next;
            Commit();
        }

        private void End(bool won)
        {
            lastEvent = won ? 2 : 3;
            if (mode == Guess || mode == Code) mode = mode == Guess ? -Guess : -Code;   // over: keys do nothing until a new game
        }

        // ---------------------------------------------------------------- sync and screen

        private void Begin()
        {
            if (!Networking.IsOwner(gameObject)) Networking.SetOwner(Networking.LocalPlayer, gameObject);
            if (lastEvent == 1) lastEvent = 0;
        }

        private void Commit()
        {
            revision++;
            RequestSerialization();
            _baselined = true;
            Draw();
            Announce();
        }

        public override void OnDeserialization()
        {
            Draw();
            if (!_baselined) { _baselined = true; _seenRevision = revision; return; }   // a late joiner's first state
            Announce();
        }

        private void Announce()
        {
            if (revision == _seenRevision) return;
            _seenRevision = revision;
            if (lastEvent == 1) EDXEvents.Send(listeners, gameStartEvent);
            else if (lastEvent == 2) { EDXEvents.Send(listeners, winEvent); EDXEvents.Send(listeners, gameOverEvent); }
            else if (lastEvent == 3) EDXEvents.Send(listeners, gameOverEvent);
        }

        private void Say(string line)
        {
            string[] old = screen.Length == 0 ? new string[0] : screen.Split(new char[] { '\n' });
            int keep = Mathf.Min(old.Length, Lines - 1);
            string s = "";
            for (int i = old.Length - keep; i < old.Length; i++) s += old[i] + "\n";
            screen = s + (line.Length > 72 ? line.Substring(0, 72) : line);
        }

        private void Draw()
        {
            if (screenText != null) screenText.text = screen;
            if (promptText != null)
            {
                if (mode == Guess) promptText.text = "Attempt " + (tries + 1) + ": press 1 to 6";
                else if (mode == Hilo) promptText.text = lastEvent == 3 ? "HI-LO to go again" : "HIGHER or LOWER?";
                else if (mode == Code) promptText.text = "Try " + (tries + 1) + ": " + input + "____".Substring(0, ArcadeRules.CodeLength - input.Length);
                else promptText.text = "guest@arcade:~$ _";
            }
            DrawBests();
        }

        public override void OnPlayerRestored(VRCPlayerApi player)
        {
            if (player == null || !player.isLocal) return;
            _restored = true;
            int v;
            _guessWins = PlayerData.TryGetInt(player, "edx-arcade.guess_wins", out v) ? v : 0;
            _hiloStreak = PlayerData.TryGetInt(player, "edx-arcade.hilo_streak", out v) ? v : 0;
            _codeTries = PlayerData.TryGetInt(player, "edx-arcade.code_tries", out v) ? v : 0;
            DrawBests();
        }

        /// Saves a best for the player who pressed the key. lower: fewer is better. Returns true for a new best.
        private bool SaveBest(string key, int value, bool lower)
        {
            int current = key == "edx-arcade.guess_wins" ? _guessWins : (key == "edx-arcade.hilo_streak" ? _hiloStreak : _codeTries);
            bool better = lower ? (current == 0 || value < current) : value > current;
            if (!better) return false;
            if (key == "edx-arcade.guess_wins") _guessWins = value;
            else if (key == "edx-arcade.hilo_streak") _hiloStreak = value;
            else _codeTries = value;
            if (_restored) PlayerData.SetInt(key, value);
            DrawBests();
            return true;
        }

        private void DrawBests()
        {
            if (bestsText == null) return;
            bestsText.text = "Your bests   classic wins " + _guessWins + "   hi-lo streak " + _hiloStreak + "   code " + (_codeTries > 0 ? _codeTries + " tries" : "-");
        }
    }
}
