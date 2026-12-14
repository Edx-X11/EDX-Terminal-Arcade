import io
import random
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(ROOT))

from edx_arcade import cli  # noqa: E402
from edx_arcade.fetch import card  # noqa: E402
from edx_arcade.rules import guess_hint, hilo_call, make_code, score_code, valid_code  # noqa: E402


def rows(name):
    for line in (ROOT / "spec" / name).read_text().splitlines():
        if line and not line.startswith("#"):
            yield line.split("\t")


class Rules(unittest.TestCase):
    def test_code_vectors(self):
        n = 0
        for secret, guess, bulls, cows in rows("code-vectors.tsv"):
            self.assertEqual((int(bulls), int(cows)), score_code(secret, guess), f"{secret} {guess}")
            n += 1
        self.assertGreater(n, 150)

    def test_hilo_vectors(self):
        for a, b, call, want in rows("hilo-vectors.tsv"):
            self.assertEqual(want, hilo_call(int(a), int(b), call))
        with self.assertRaises(ValueError):
            hilo_call(1, 2, "sideways")

    def test_codes(self):
        for _ in range(500):
            self.assertTrue(valid_code(make_code()))
        for bad in ("1123", "123", "12345", "12a4", "١٢٣٤", ""):
            self.assertFalse(valid_code(bad), bad)

    def test_guess(self):
        self.assertEqual([guess_hint(3, n) for n in (0, 1, 3, 6, 7)], ["outside", "low", "win", "high", "outside"])


class Games(unittest.TestCase):
    def play(self, keys, game=None, seed=4):
        out = []
        cli.SCORES = Path(self.tmp) / "scores.json"
        arcade = cli.Arcade(colour=False, inp=lambda prompt: keys.pop(0), out=out.append, rng=random.Random(seed))
        code = arcade.run(game)
        return code, "\n".join(map(str, out)), arcade

    def setUp(self):
        import tempfile
        self.tmp = tempfile.mkdtemp()

    def test_guess_like_the_original(self):
        rng = random.Random(4)
        secret = rng.randint(1, 6)
        code, out, _ = self.play(["x", "²", "٣", "9", str(secret)], "guess")
        self.assertIn("Welcome to EDX'S", out)
        self.assertIn("Invalid input. Please enter a valid number.", out)
        self.assertIn("Please enter a number between 1 and 6.", out)
        self.assertIn("Congratulations! You guessed correctly!", out)

    def test_code_keeps_the_best(self):
        secret = make_code(random.Random(4))
        _, out, arcade = self.play(["12", "1123", secret], "code")
        self.assertIn("Four different digits", out)
        self.assertIn("Cracked it in 1! A new best!", out)
        self.assertEqual(arcade.scores["code_tries"], 1)

    def test_hilo_ends_on_a_wrong_call(self):
        _, out, arcade = self.play(["x"] + ["h", "l"] * 40, "hilo")
        self.assertIn("Type h or l", out)
        self.assertIn("Run over: a streak of", out)
        self.assertIn("hilo_streak", arcade.scores)

    def test_menu_and_unknown(self):
        code, out, _ = self.play(["nope", "scores", "exit"])
        self.assertEqual(code, 0)
        self.assertIn("No command nope", out)
        self.assertIn("Best higher-or-lower streak", out)
        code, out, _ = self.play([], "pacman")
        self.assertEqual(code, 2)

    def test_fetch(self):
        text = card(colour=False)
        for k in ("OS:", "Kernel:", "Python:", "E_DX"):
            self.assertIn(k, text)


if __name__ == "__main__":
    unittest.main()
