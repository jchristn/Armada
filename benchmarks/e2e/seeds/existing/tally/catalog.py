"""Products and the catalog that holds them."""


class Product:
    """A product for sale. Prices are integer cents."""

    def __init__(self, sku, name, price_cents):
        if not sku or not sku.strip():
            raise ValueError("sku is required")
        if int(price_cents) < 0:
            raise ValueError("price cannot be negative")
        self.sku = sku.strip().upper()
        self.name = name
        self.price_cents = int(price_cents)

    def to_dict(self):
        return {"sku": self.sku, "name": self.name, "price_cents": self.price_cents}

    @classmethod
    def from_dict(cls, data):
        return cls(data["sku"], data["name"], data["price_cents"])


class Catalog:
    """Products by SKU. SKUs are case-insensitive and stored upper case."""

    def __init__(self):
        self._products = {}

    def add(self, product):
        if product.sku in self._products:
            raise ValueError("duplicate sku: " + product.sku)
        self._products[product.sku] = product
        return product

    def get(self, sku):
        product = self._products.get(sku.strip().upper())
        if product is None:
            raise KeyError("unknown sku: " + sku)
        return product

    def products(self):
        """All products, sorted by SKU."""
        return [self._products[k] for k in sorted(self._products)]

    def __contains__(self, sku):
        return sku.strip().upper() in self._products

    def __len__(self):
        return len(self._products)
