import os
import subprocess
import sys
import tempfile
import unittest

from textkit.words import tokenize, top_words

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


class TokenizeAcceptance(unittest.TestCase):
    def test_example(self):
        self.assertEqual(["don't", "stop", "quoted", "42x"], tokenize("Don't stop -- 'quoted' 42x!"))

    def test_apostrophe_only_and_empty(self):
        self.assertEqual([], tokenize(""))
        self.assertEqual([], tokenize("'' ' --"))
        self.assertEqual(["it's"], tokenize("''It's''"))

    def test_lowercase_and_order(self):
        self.assertEqual(["the", "cat", "the"], tokenize("The CAT, the."))


class TopWordsAcceptance(unittest.TestCase):
    def test_ordering(self):
        text = "b a c b a b d"
        self.assertEqual([("b", 3), ("a", 2), ("c", 1)], [tuple(x) for x in top_words(text, 3)])

    def test_n_larger_than_vocabulary(self):
        self.assertEqual([("x", 1)], [tuple(x) for x in top_words("x", 10)])

    def test_bad_n(self):
        with self.assertRaises(ValueError):
            top_words("a", 0)


class CliAcceptance(unittest.TestCase):
    def run_cli(self, *args):
        return subprocess.run([sys.executable, "-m", "textkit"] + list(args), cwd=ROOT, capture_output=True, text=True, timeout=60)

    def test_top(self):
        handle, path = tempfile.mkstemp(suffix=".txt")
        with os.fdopen(handle, "w", encoding="utf-8") as h:
            h.write("Red blue red. Green red blue!\n")
        try:
            result = self.run_cli("top", path, "--n", "2")
            self.assertEqual(0, result.returncode, result.stderr)
            self.assertEqual(["red\t3", "blue\t2"], result.stdout.splitlines())
            default = self.run_cli("top", path)
            self.assertEqual(["red\t3", "blue\t2", "green\t1"], default.stdout.splitlines())
        finally:
            os.remove(path)

    def test_missing_file(self):
        result = self.run_cli("top", os.path.join(tempfile.gettempdir(), "no-such-file-textkit.txt"))
        self.assertEqual(1, result.returncode)
        self.assertTrue(result.stderr.strip())


if __name__ == "__main__":
    unittest.main()
