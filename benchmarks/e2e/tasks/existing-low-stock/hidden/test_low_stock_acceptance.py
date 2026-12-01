import io
import os
import tempfile
import unittest

from tally.catalog import Catalog, Product
from tally.cli import main
from tally.inventory import Inventory
from tally.store import Store


class LowStockAcceptance(unittest.TestCase):
    def setUp(self):
        catalog = Catalog()
        for sku in ("WIDGET", "GADGET", "SPROCKET", "BOLT"):
            catalog.add(Product(sku, sku.title(), 100))
        inventory = Inventory()
        inventory.receive("WIDGET", 10)
        inventory.reserve("WIDGET", 8)
        inventory.receive("GADGET", 4)
        inventory.receive("SPROCKET", 50)
        inventory.receive("BOLT", 2)
        handle, self.path = tempfile.mkstemp(suffix=".json")
        os.close(handle)
        Store(catalog, inventory).save(self.path)
        with open(self.path, "rb") as h:
            self.original = h.read()

    def tearDown(self):
        os.remove(self.path)

    def run_cli(self, *args):
        out = io.StringIO()
        code = main(["--data", self.path, "low-stock"] + list(args), out)
        return code, out.getvalue()

    def test_default_threshold(self):
        code, text = self.run_cli()
        self.assertEqual(0, code)
        self.assertEqual(["BOLT\t2", "WIDGET\t2", "GADGET\t4"], text.splitlines())

    def test_custom_threshold(self):
        code, text = self.run_cli("--threshold", "3")
        self.assertEqual(0, code)
        self.assertEqual(["BOLT\t2", "WIDGET\t2"], text.splitlines())

    def test_none_low(self):
        code, text = self.run_cli("--threshold", "1")
        self.assertEqual(0, code)
        self.assertEqual("no low stock", text.strip())

    def test_bad_threshold(self):
        code, _ = self.run_cli("--threshold", "0")
        self.assertEqual(2, code)

    def test_read_only(self):
        self.run_cli()
        with open(self.path, "rb") as h:
            self.assertEqual(self.original, h.read())


if __name__ == "__main__":
    unittest.main()
