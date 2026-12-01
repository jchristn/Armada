"""Stock on hand. Reserved stock belongs to open orders and is not available."""


class Inventory:
    def __init__(self):
        self._on_hand = {}
        self._reserved = {}

    def receive(self, sku, quantity):
        """Add stock."""
        quantity = int(quantity)
        if quantity <= 0:
            raise ValueError("quantity must be positive")
        sku = sku.upper()
        self._on_hand[sku] = self._on_hand.get(sku, 0) + quantity

    def on_hand(self, sku):
        return self._on_hand.get(sku.upper(), 0)

    def reserved(self, sku):
        return self._reserved.get(sku.upper(), 0)

    def available(self, sku):
        return self.on_hand(sku) - self.reserved(sku)

    def reserve(self, sku, quantity):
        """Reserve stock for an order; raises ValueError when not enough is available."""
        quantity = int(quantity)
        if quantity <= 0:
            raise ValueError("quantity must be positive")
        sku = sku.upper()
        if self.available(sku) < quantity:
            raise ValueError("insufficient stock for %s: %d available, %d requested" % (sku, self.available(sku), quantity))
        self._reserved[sku] = self._reserved.get(sku, 0) + quantity

    def release(self, sku, quantity):
        """Return reserved stock to available."""
        quantity = int(quantity)
        sku = sku.upper()
        if quantity <= 0 or quantity > self.reserved(sku):
            raise ValueError("cannot release %d of %s" % (quantity, sku))
        self._reserved[sku] -= quantity
        if self._reserved[sku] == 0:
            del self._reserved[sku]

    def skus(self):
        return sorted(set(self._on_hand) | set(self._reserved))

    def to_dict(self):
        return {"on_hand": dict(self._on_hand), "reserved": dict(self._reserved)}

    @classmethod
    def from_dict(cls, data):
        inv = cls()
        inv._on_hand = {k.upper(): int(v) for k, v in data.get("on_hand", {}).items()}
        inv._reserved = {k.upper(): int(v) for k, v in data.get("reserved", {}).items()}
        return inv
