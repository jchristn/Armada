import unittest

from tally.orders import CANCELLED, OrderService
from tests.helpers import sample


class OrderTests(unittest.TestCase):
    def test_place_order_totals(self):
        catalog, inventory = sample()
        service = OrderService(catalog, inventory, tax_rate_percent="8.25")
        order = service.place_order({"WIDGET": 2, "gadget": 1})
        self.assertEqual(3499, order.subtotal_cents)
        self.assertEqual(289, order.tax_cents)
        self.assertEqual(3788, order.total_cents)
        self.assertEqual(8, inventory.available("WIDGET"))

    def test_insufficient_stock_reserves_nothing(self):
        catalog, inventory = sample()
        service = OrderService(catalog, inventory)
        with self.assertRaises(ValueError):
            service.place_order({"WIDGET": 1, "GADGET": 99})
        self.assertEqual(10, inventory.available("WIDGET"))

    def test_cancel_single_line_order(self):
        catalog, inventory = sample()
        service = OrderService(catalog, inventory)
        order = service.place_order({"WIDGET": 3})
        service.cancel(order.order_id)
        self.assertEqual(CANCELLED, service.get(order.order_id).status)
        self.assertEqual(10, inventory.available("WIDGET"))


if __name__ == "__main__":
    unittest.main()
