// EDX Terminal Arcade for VRChat, by Maddie/Matta (E_DX). MIT licence: see LICENSE.md in the package.
//
// The arcade's rules for UdonSharp, the same as the Python arcade (edx_arcade/rules.py) and the website
// (arcade.etworks.xyz), tested against the same spec/code-vectors.tsv and spec/hilo-vectors.tsv:
//   guess  a number from 1 to 6 in 3 tries          GuessHint
//   hilo   call the next die roll higher or lower    HiloCall (a tie is safe)
//   code   4 different digits in 10 tries            ScoreCode: bulls (right place) and cows (right digit, wrong place)

namespace RBI.Arcade
{
    public static class ArcadeRules
    {
        public const int GuessLow = 1, GuessHigh = 6, GuessTries = 3;
        public const int CodeLength = 4, CodeTries = 10;

        // GuessHint results
        public const int Outside = 0, Win = 1, Low = 2, High = 3;
        // HiloCall results
        public const int Wrong = 0, Right = 1, Tie = 2, BadCall = -1;

        public static int GuessHint(int secret, int n)
        {
            if (n < GuessLow || n > GuessHigh) return Outside;
            if (n == secret) return Win;
            return n < secret ? Low : High;
        }

        /// higher: true for a call of "higher", false for "lower".
        public static int HiloCall(int current, int next, bool higher)
        {
            if (next == current) return Tie;
            return (next > current) == higher ? Right : Wrong;
        }

        /// The same, from the words the Python arcade uses ("higher" or "lower"); BadCall for anything else.
        public static int HiloCallNamed(int current, int next, string call)
        {
            if (call == "higher") return HiloCall(current, next, true);
            if (call == "lower") return HiloCall(current, next, false);
            return BadCall;
        }

        /// Four different ASCII digits.
        public static bool ValidCode(string text)
        {
            if (text == null || text.Length != CodeLength) return false;
            for (int i = 0; i < CodeLength; i++)
            {
                char c = text[i];
                if (c < '0' || c > '9') return false;
                for (int j = 0; j < i; j++) if (text[j] == c) return false;
            }
            return true;
        }

        /// Bulls: right digit in the right place.
        public static int Bulls(string secret, string guess)
        {
            int n = 0;
            for (int i = 0; i < CodeLength && i < secret.Length && i < guess.Length; i++) if (secret[i] == guess[i]) n++;
            return n;
        }

        /// Cows: a digit of the secret that's in the guess, but somewhere else.
        public static int Cows(string secret, string guess)
        {
            int common = 0;
            for (int i = 0; i < secret.Length; i++)
            {
                bool seenBefore = false;
                for (int j = 0; j < i; j++) if (secret[j] == secret[i]) seenBefore = true;
                if (!seenBefore && guess.IndexOf(secret[i]) >= 0) common++;
            }
            return common - Bulls(secret, guess);
        }

        /// A code from ten numbers 0 to 9 in some order (shuffle 0..9, then take the first four).
        public static string CodeFromOrder(int[] order)
        {
            string s = "";
            for (int i = 0; i < CodeLength && order != null && i < order.Length; i++) s += order[i].ToString();
            return s;
        }

        /// "●●○·": the feedback line, bulls then cows then dots for the rest.
        public static string Pegs(int bulls, int cows)
        {
            string s = "";
            for (int i = 0; i < bulls; i++) s += "●";
            for (int i = 0; i < cows; i++) s += "○";
            for (int i = bulls + cows; i < CodeLength; i++) s += "·";
            return s;
        }
    }
}
