import unittest

from tally.catalog import Catalog, Product
from tally.inventory import Inventory
from tally.orders import CANCELLED, OrderService


def sample():
    catalog = Catalog()
    for sku, price in (("WIDGET", 1250), ("GADGET", 999), ("SPROCKET", 300)):
        catalog.add(Product(sku, sku.title(), price))
    inventory = Inventory()
    inventory.receive("WIDGET", 10)
    inventory.receive("GADGET", 4)
    inventory.receive("SPROCKET", 50)
    return catalog, inventory


class CancelAcceptance(unittest.TestCase):
    def test_every_line_released(self):
        catalog, inventory = sample()
        service = OrderService(catalog, inventory)
        order = service.place_order({"WIDGET": 2, "GADGET": 3, "SPROCKET": 7})
        service.cancel(order.order_id)
        self.assertEqual(CANCELLED, service.get(order.order_id).status)
        self.assertEqual((10, 4, 50), (inventory.available("WIDGET"), inventory.available("GADGET"), inventory.available("SPROCKET")))
        self.assertEqual(0, inventory.reserved("GADGET"))

    def test_second_cancel_raises_and_changes_nothing(self):
        catalog, inventory = sample()
        service = OrderService(catalog, inventory)
        keep = service.place_order({"WIDGET": 1, "GADGET": 1})
        order = service.place_order({"WIDGET": 2, "GADGET": 3})
        service.cancel(order.order_id)
        with self.assertRaises(ValueError):
            service.cancel(order.order_id)
        self.assertEqual(9, inventory.available("WIDGET"))
        self.assertEqual(3, inventory.available("GADGET"))
        self.assertEqual("open", service.get(keep.order_id).status)

    def test_other_orders_untouched(self):
        catalog, inventory = sample()
        service = OrderService(catalog, inventory)
        a = service.place_order({"WIDGET": 4, "SPROCKET": 5})
        b = service.place_order({"WIDGET": 3, "SPROCKET": 6})
        service.cancel(a.order_id)
        self.assertEqual(3, inventory.reserved("WIDGET"))
        self.assertEqual(6, inventory.reserved("SPROCKET"))
        service.cancel(b.order_id)
        self.assertEqual(0, inventory.reserved("WIDGET"))


if __name__ == "__main__":
    unittest.main()
