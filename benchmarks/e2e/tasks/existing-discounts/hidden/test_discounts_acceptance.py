import io
import json
import os
import tempfile
import unittest

from tally.catalog import Catalog, Product
from tally.cli import main
from tally.discounts import DiscountCode
from tally.inventory import Inventory
from tally.orders import OrderService
from tally.store import Store


def sample():
    catalog = Catalog()
    catalog.add(Product("WIDGET", "Widget", 1250))
    catalog.add(Product("GADGET", "Gadget", 999))
    inventory = Inventory()
    inventory.receive("WIDGET", 10)
    inventory.receive("GADGET", 4)
    return catalog, inventory


class DiscountCodeAcceptance(unittest.TestCase):
    def test_exactly_one_kind(self):
        with self.assertRaises(ValueError):
            DiscountCode("X")
        with self.assertRaises(ValueError):
            DiscountCode("X", percent=10, amount_cents=100)

    def test_bounds(self):
        for bad in (0, -5, 101):
            with self.assertRaises(ValueError):
                DiscountCode("X", percent=bad)
        with self.assertRaises(ValueError):
            DiscountCode("X", amount_cents=0)

    def test_code_normalised(self):
        self.assertEqual("SAVE10", DiscountCode(" save10 ", percent=10).code)

    def test_discount_for(self):
        self.assertEqual(350, DiscountCode("P", percent=10).discount_for(3499))
        self.assertEqual(0, DiscountCode("M", percent=10, min_subtotal_cents=5000).discount_for(3499))
        self.assertEqual(500, DiscountCode("A", amount_cents=500).discount_for(3499))
        self.assertEqual(999, DiscountCode("A", amount_cents=5000).discount_for(999))


class OrderDiscountAcceptance(unittest.TestCase):
    def test_percent_discount_taxed_after(self):
        catalog, inventory = sample()
        service = OrderService(catalog, inventory, tax_rate_percent="8.25", discounts=[DiscountCode("SAVE10", percent=10)])
        order = service.place_order({"WIDGET": 2, "GADGET": 1}, discount_code="save10")
        self.assertEqual("SAVE10", order.discount_code)
        self.assertEqual(3499, order.subtotal_cents)
        self.assertEqual(350, order.discount_cents)
        self.assertEqual(260, order.tax_cents)
        self.assertEqual(3409, order.total_cents)

    def test_no_code(self):
        catalog, inventory = sample()
        service = OrderService(catalog, inventory, tax_rate_percent="8.25", discounts=[DiscountCode("SAVE10", percent=10)])
        order = service.place_order({"WIDGET": 2, "GADGET": 1})
        self.assertIsNone(order.discount_code)
        self.assertEqual(0, order.discount_cents)
        self.assertEqual(3788, order.total_cents)

    def test_unknown_code_reserves_nothing(self):
        catalog, inventory = sample()
        service = OrderService(catalog, inventory, discounts=[DiscountCode("SAVE10", percent=10)])
        with self.assertRaises(ValueError):
            service.place_order({"WIDGET": 2}, discount_code="NOPE")
        self.assertEqual(10, inventory.available("WIDGET"))

    def test_amount_capped_at_subtotal(self):
        catalog, inventory = sample()
        service = OrderService(catalog, inventory, tax_rate_percent=10, discounts=[DiscountCode("BIG", amount_cents=100000)])
        order = service.place_order({"GADGET": 1}, discount_code="BIG")
        self.assertEqual(999, order.discount_cents)
        self.assertEqual(0, order.tax_cents)
        self.assertEqual(0, order.total_cents)


class StoreAndCliAcceptance(unittest.TestCase):
    def setUp(self):
        catalog, inventory = sample()
        handle, self.path = tempfile.mkstemp(suffix=".json")
        os.close(handle)
        Store(catalog, inventory, "10").save(self.path)
        with open(self.path, "r", encoding="utf-8") as h:
            data = json.load(h)
        data["discounts"] = [{"code": "FIVE", "amount_cents": 500, "min_subtotal_cents": 0}]
        with open(self.path, "w", encoding="utf-8") as h:
            json.dump(data, h)

    def tearDown(self):
        os.remove(self.path)

    def test_store_round_trips_discounts(self):
        store = Store.load(self.path)
        self.assertEqual(["FIVE"], [d.code for d in store.discounts])
        store.save(self.path)
        self.assertEqual(["FIVE"], [d.code for d in Store.load(self.path).discounts])

    def test_store_without_discounts(self):
        catalog, inventory = sample()
        self.assertEqual([], list(Store(catalog, inventory).discounts))

    def test_cli_code(self):
        out = io.StringIO()
        self.assertEqual(0, main(["--data", self.path, "order", "WIDGET=2", "--code", "five"], out))
        lines = out.getvalue().splitlines()
        self.assertIn("subtotal 25.00", lines)
        self.assertIn("discount 5.00", lines)
        self.assertIn("tax 2.00", lines)
        self.assertIn("total 22.00", lines)
        self.assertLess(lines.index("subtotal 25.00"), lines.index("discount 5.00"))
        self.assertLess(lines.index("discount 5.00"), lines.index("tax 2.00"))

    def test_cli_unknown_code(self):
        out = io.StringIO()
        self.assertEqual(2, main(["--data", self.path, "order", "WIDGET=2", "--code", "NOPE"], out))


if __name__ == "__main__":
    unittest.main()
