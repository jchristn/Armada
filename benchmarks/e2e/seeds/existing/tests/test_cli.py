import io
import os
import tempfile
import unittest

from tally.cli import main
from tally.store import Store
from tests.helpers import sample


class CliTests(unittest.TestCase):
    def setUp(self):
        catalog, inventory = sample()
        handle, self.path = tempfile.mkstemp(suffix=".json")
        os.close(handle)
        Store(catalog, inventory, "10").save(self.path)

    def tearDown(self):
        os.remove(self.path)

    def test_list(self):
        out = io.StringIO()
        self.assertEqual(0, main(["--data", self.path, "list"], out))
        self.assertIn("WIDGET\tWidget\t12.50\t10", out.getvalue())

    def test_order_saves_reservation(self):
        out = io.StringIO()
        self.assertEqual(0, main(["--data", self.path, "order", "WIDGET=2"], out))
        self.assertIn("total 27.50", out.getvalue())
        self.assertEqual(8, Store.load(self.path).inventory.available("WIDGET"))


if __name__ == "__main__":
    unittest.main()
