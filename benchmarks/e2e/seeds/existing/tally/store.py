"""A store is a catalog, an inventory and a tax rate, saved as one JSON file."""

import json

from tally.catalog import Catalog, Product
from tally.inventory import Inventory


class Store:
    def __init__(self, catalog=None, inventory=None, tax_rate_percent=0):
        self.catalog = catalog or Catalog()
        self.inventory = inventory or Inventory()
        self.tax_rate_percent = tax_rate_percent

    @classmethod
    def load(cls, path):
        with open(path, "r", encoding="utf-8") as handle:
            data = json.load(handle)
        catalog = Catalog()
        for item in data.get("products", []):
            catalog.add(Product.from_dict(item))
        inventory = Inventory.from_dict(data.get("inventory", {}))
        return cls(catalog, inventory, data.get("tax_rate_percent", 0))

    def save(self, path):
        data = {
            "tax_rate_percent": self.tax_rate_percent,
            "products": [p.to_dict() for p in self.catalog.products()],
            "inventory": self.inventory.to_dict(),
        }
        with open(path, "w", encoding="utf-8") as handle:
            json.dump(data, handle, indent=2, sort_keys=True)
            handle.write("\n")
