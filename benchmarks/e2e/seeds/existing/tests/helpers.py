from tally.catalog import Catalog, Product
from tally.inventory import Inventory


def sample():
    catalog = Catalog()
    catalog.add(Product("WIDGET", "Widget", 1250))
    catalog.add(Product("GADGET", "Gadget", 999))
    catalog.add(Product("SPROCKET", "Sprocket", 300))
    inventory = Inventory()
    inventory.receive("WIDGET", 10)
    inventory.receive("GADGET", 4)
    inventory.receive("SPROCKET", 50)
    return catalog, inventory
