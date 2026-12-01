import unittest

from tally.inventory import Inventory


class InventoryTests(unittest.TestCase):
    def test_reserve_and_release(self):
        inv = Inventory()
        inv.receive("widget", 5)
        inv.reserve("WIDGET", 3)
        self.assertEqual(2, inv.available("WIDGET"))
        inv.release("WIDGET", 3)
        self.assertEqual(5, inv.available("WIDGET"))

    def test_cannot_over_reserve(self):
        inv = Inventory()
        inv.receive("A", 1)
        with self.assertRaises(ValueError):
            inv.reserve("A", 2)

    def test_round_trip(self):
        inv = Inventory()
        inv.receive("A", 4)
        inv.reserve("A", 1)
        copy = Inventory.from_dict(inv.to_dict())
        self.assertEqual(3, copy.available("A"))


if __name__ == "__main__":
    unittest.main()
