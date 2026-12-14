"""The games' rules, with no input or output, shared with the website (site/static/arcade.js).

guess  the original EDX's Terminal Number Game: a number from 1 to 6, three attempts.
hilo   a die is rolled; say whether the next roll is higher or lower. A tie is safe. One wrong call ends the run.
code   Bulls and Cows: a secret of four different digits; bulls are right digits in the right place, cows are right
       digits in the wrong place. Ten tries.
"""
import random

GUESS_LOW, GUESS_HIGH, GUESS_TRIES = 1, 6, 3
CODE_LENGTH, CODE_TRIES = 4, 10


def guess_hint(secret, n):
    """'win', 'low' (guess too low), 'high', or 'outside'."""
    if not GUESS_LOW <= n <= GUESS_HIGH:
        return "outside"
    return "win" if n == secret else "low" if n < secret else "high"


def hilo_call(current, nxt, call):
    """'right', 'wrong' or 'tie' for a call of 'higher' or 'lower' when current is followed by nxt."""
    if call not in ("higher", "lower"):
        raise ValueError("call is 'higher' or 'lower'")
    if nxt == current:
        return "tie"
    return "right" if (nxt > current) == (call == "higher") else "wrong"


def make_code(rng=None):
    return "".join((rng or random.SystemRandom()).sample("0123456789", CODE_LENGTH))


def valid_code(text):
    """Four different digits."""
    return len(text) == CODE_LENGTH and text.isdigit() and text.isascii() and len(set(text)) == CODE_LENGTH


def score_code(secret, guess):
    """(bulls, cows)."""
    bulls = sum(a == b for a, b in zip(secret, guess))
    cows = len(set(secret) & set(guess)) - bulls
    return bulls, cows
