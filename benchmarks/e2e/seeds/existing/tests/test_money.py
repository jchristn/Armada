import unittest

from tally.money import format_cents, percent_of, to_cents


class MoneyTests(unittest.TestCase):
    def test_to_cents(self):
        self.assertEqual(1250, to_cents("12.5"))
        self.assertEqual(300, to_cents("3"))
        self.assertEqual(1, to_cents("0.005"))

    def test_to_cents_rejects_bad_input(self):
        with self.assertRaises(ValueError):
            to_cents("abc")
        with self.assertRaises(ValueError):
            to_cents("-1")

    def test_format(self):
        self.assertEqual("12.34", format_cents(1234))
        self.assertEqual("0.05", format_cents(5))
        self.assertEqual("-1.00", format_cents(-100))

    def test_percent_of_rounds_half_up(self):
        self.assertEqual(82, percent_of(999, "8.25"))
        self.assertEqual(83, percent_of(1000, "8.25"))
        self.assertEqual(1, percent_of(10, 5))


if __name__ == "__main__":
    unittest.main()
