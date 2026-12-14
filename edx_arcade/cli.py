"""EDX Terminal Arcade: python3 main.py, then type a game's name. Or run one directly: python3 main.py hilo"""
import json
import random
import sys
from pathlib import Path

from . import __version__
from .fetch import card
from .rules import (CODE_TRIES, GUESS_HIGH, GUESS_LOW, GUESS_TRIES, guess_hint, hilo_call, make_code, score_code,
                    valid_code)

SCORES = Path.home() / ".edx-arcade.json"
DICE = "⚀⚁⚂⚃⚄⚅"


class Arcade:
    def __init__(self, colour=True, inp=input, out=print, rng=None):
        self.colour, self.input, self.out = colour, inp, out
        self.rng = rng or random.SystemRandom()
        self.scores = self.load()

    # ------------------------------------------------------------ looks
    def c(self, text, rgb):
        return f"\033[38;2;{rgb}m{text}\033[0m" if self.colour else text

    def rose(self, t): return self.c(t, "231;163;173")
    def dim(self, t): return self.c(t, "158;140;153")
    def good(self, t): return self.c(t, "143;214;165")
    def bad(self, t): return self.c(t, "236;122;152")

    def ask(self, prompt):
        return self.input(self.rose(prompt)).strip()

    # ------------------------------------------------------------ scores
    def load(self):
        try:
            return json.loads(SCORES.read_text())
        except (OSError, ValueError):
            return {}

    def best(self, key, value, lower=False):
        old = self.scores.get(key)
        if old is None or (value < old if lower else value > old):
            self.scores[key] = value
            try:
                SCORES.write_text(json.dumps(self.scores))
            except OSError:
                pass
            return True
        return False

    # ------------------------------------------------------------ games
    def splash(self):
        self.out(self.rose("*********************************************************"))
        self.out(self.rose("*") + "              Welcome to EDX'S                         " + self.rose("*"))
        self.out(self.rose("*") + "                  Terminal Number Game                 " + self.rose("*"))
        self.out(self.rose("*********************************************************"))

    def guess(self):
        self.splash()
        secret = self.rng.randint(GUESS_LOW, GUESS_HIGH)
        self.out(f"You have {GUESS_TRIES} attempts to guess the correct number between {GUESS_LOW} and {GUESS_HIGH}.")
        attempt = 0
        while attempt < GUESS_TRIES:
            text = self.ask(f"Attempt {attempt + 1}: ")
            if not (text.isascii() and text.isdigit()):
                self.out("Invalid input. Please enter a valid number.")
                continue
            hint = guess_hint(secret, int(text))
            if hint == "outside":
                self.out(f"Please enter a number between {GUESS_LOW} and {GUESS_HIGH}.")
                continue
            attempt += 1
            if hint == "win":
                self.out(self.good("Congratulations! You guessed correctly!"))
                self.best("guess_wins", self.scores.get("guess_wins", 0) + 1)
                return True
            if attempt < GUESS_TRIES:
                self.out("Your guess is too high." if hint == "high" else "Your guess is too low.")
        self.out(self.bad(f"Sorry, you've used all your attempts. The number was {secret}"))
        return False

    def hilo(self):
        self.out(self.rose("HIGHER OR LOWER") + ": the die is rolled. Will the next roll be higher or lower? A tie is safe.")
        current, streak = self.rng.randint(1, 6), 0
        while True:
            self.out(f"The die shows {DICE[current - 1]}  {current}" + self.dim(f"   streak {streak}"))
            call = self.ask("(h)igher or (l)ower? ").lower()
            if call in ("q", "quit"):
                break
            if call not in ("h", "higher", "l", "lower"):
                self.out("Type h or l (or q to stop).")
                continue
            nxt = self.rng.randint(1, 6)
            result = hilo_call(current, nxt, "higher" if call.startswith("h") else "lower")
            self.out(f"Rolled {DICE[nxt - 1]}  {nxt}: " + {"right": self.good("right!"), "tie": self.dim("a tie, you're safe."), "wrong": self.bad("wrong.")}[result])
            if result == "right":
                streak += 1
            if result == "wrong":
                break
            current = nxt
        record = self.best("hilo_streak", streak)
        self.out(f"Run over: a streak of {streak}." + (self.good(" A new best!") if record and streak else f" Best: {self.scores.get('hilo_streak', 0)}."))
        return streak

    def code(self):
        self.out(self.rose("CODEBREAKER") + f": guess the 4 different digits. Bulls are right and in place, cows are right but elsewhere. {CODE_TRIES} tries.")
        secret = make_code(self.rng)
        tries = 0
        while tries < CODE_TRIES:
            text = self.ask(f"Try {tries + 1}: ")
            if text.lower() in ("q", "quit"):
                break
            if not valid_code(text):
                self.out("Four different digits, like 4071.")
                continue
            tries += 1
            bulls, cows = score_code(secret, text)
            if bulls == 4:
                record = self.best("code_tries", tries, lower=True)
                self.out(self.good(f"Cracked it in {tries}!") + (self.good(" A new best!") if record else ""))
                return tries
            self.out(f"  {self.good('●') * bulls}{self.rose('○') * cows}{self.dim('·') * (4 - bulls - cows)}   {bulls} bull{'s' if bulls != 1 else ''}, {cows} cow{'s' if cows != 1 else ''}")
        self.out(self.bad(f"The code was {secret}."))
        return None

    def show_scores(self):
        s = self.scores
        self.out(f"Classic wins: {s.get('guess_wins', 0)}   Best higher-or-lower streak: {s.get('hilo_streak', 0)}   Fewest codebreaker tries: {s.get('code_tries', '–')}")

    def help(self):
        self.out(self.rose(f"EDX Terminal Arcade {__version__}"))
        for name, what in [("guess", "the original: a number from 1 to 6, three attempts"), ("hilo", "higher or lower with a die, for a streak"),
                           ("code", "codebreaker: four digits, bulls and cows"), ("fetch", "a card about this computer"),
                           ("scores", "your bests"), ("help", "this"), ("exit", "leave")]:
            self.out(f"  {self.rose(name.ljust(7))} {what}")

    def run(self, first=None):
        games = {"guess": self.guess, "hilo": self.hilo, "code": self.code, "scores": self.show_scores, "help": self.help,
                 "fetch": lambda: self.out(card(self.colour))}
        if first:
            if first not in games:
                self.out(f"No game called {first}. Try: {', '.join(games)}")
                return 2
            games[first]()
            return 0
        self.help()
        while True:
            try:
                cmd = self.ask("arcade$ ").lower()
            except (EOFError, KeyboardInterrupt):
                self.out("\nBye!")
                return 0
            if cmd in ("exit", "quit", "q"):
                self.out("Bye!")
                return 0
            if cmd == "clear":
                self.out("\033[2J\033[H" if self.colour else "")
            elif cmd in games:
                try:
                    games[cmd]()
                except (EOFError, KeyboardInterrupt):
                    self.out("\nBack to the arcade.")
            elif cmd:
                self.out(f"No command {cmd}. Type help.")


def _console():
    """Make the terminal safe to print to, and say whether it shows colours. Old consoles (Windows 7 and 8, or output
    sent to a file on Windows) can't show every symbol, so those print as '?' rather than crashing; Windows consoles
    that can't understand colour codes get none."""
    for stream in (sys.stdout, sys.stderr):
        try:
            "\u2588\u2591\u2680\u25cf\u2013".encode(stream.encoding or "ascii")
        except (UnicodeEncodeError, LookupError):
            try:
                stream.reconfigure(errors="replace")
            except (AttributeError, ValueError):
                pass
    if sys.platform != "win32":
        return True
    try:
        import ctypes
        k = ctypes.windll.kernel32
        h = k.GetStdHandle(-11)
        mode = ctypes.c_uint32()
        return bool(k.GetConsoleMode(h, ctypes.byref(mode)) and k.SetConsoleMode(h, mode.value | 0x0004))
    except (AttributeError, OSError):
        return False


def main(argv=None):
    argv = sys.argv[1:] if argv is None else argv
    if argv and argv[0] in ("--version", "-V"):
        print(f"EDX Terminal Arcade {__version__}")
        return 0
    plain = "--plain" in argv
    args = [a for a in argv if a != "--plain"]
    try:
        return Arcade(colour=_console() and not plain and sys.stdout.isatty()).run(args[0] if args else None)
    except (EOFError, KeyboardInterrupt):
        print("\nBye!")
        return 0
