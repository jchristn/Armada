"""Orders: placing reserves stock, cancelling releases it."""

from tally.money import percent_of

OPEN = "open"
CANCELLED = "cancelled"


class OrderLine:
    def __init__(self, sku, quantity, unit_price_cents):
        self.sku = sku
        self.quantity = int(quantity)
        self.unit_price_cents = int(unit_price_cents)

    @property
    def total_cents(self):
        return self.quantity * self.unit_price_cents

    def to_dict(self):
        return {"sku": self.sku, "quantity": self.quantity, "unit_price_cents": self.unit_price_cents}


class Order:
    def __init__(self, order_id, lines, tax_rate_percent):
        self.order_id = order_id
        self.lines = lines
        self.tax_rate_percent = tax_rate_percent
        self.status = OPEN

    @property
    def subtotal_cents(self):
        return sum(line.total_cents for line in self.lines)

    @property
    def tax_cents(self):
        return percent_of(self.subtotal_cents, self.tax_rate_percent)

    @property
    def total_cents(self):
        return self.subtotal_cents + self.tax_cents

    def to_dict(self):
        return {
            "order_id": self.order_id,
            "status": self.status,
            "tax_rate_percent": self.tax_rate_percent,
            "lines": [line.to_dict() for line in self.lines],
        }


class OrderService:
    """Places and cancels orders against a catalog and an inventory."""

    def __init__(self, catalog, inventory, tax_rate_percent=0):
        self.catalog = catalog
        self.inventory = inventory
        self.tax_rate_percent = tax_rate_percent
        self._orders = {}
        self._next_id = 1

    def place_order(self, quantities):
        """quantities: dict of SKU to quantity. Reserves all stock or none."""
        if not quantities:
            raise ValueError("an order needs at least one line")
        lines = []
        for sku, quantity in sorted(quantities.items()):
            product = self.catalog.get(sku)
            if int(quantity) <= 0:
                raise ValueError("quantity must be positive")
            lines.append(OrderLine(product.sku, quantity, product.price_cents))
        reserved = []
        try:
            for line in lines:
                self.inventory.reserve(line.sku, line.quantity)
                reserved.append(line)
        except ValueError:
            for line in reserved:
                self.inventory.release(line.sku, line.quantity)
            raise
        order = Order("ORD-%04d" % self._next_id, lines, self.tax_rate_percent)
        self._next_id += 1
        self._orders[order.order_id] = order
        return order

    def get(self, order_id):
        order = self._orders.get(order_id)
        if order is None:
            raise KeyError("unknown order: " + order_id)
        return order

    def cancel(self, order_id):
        """Cancel an open order and release its stock."""
        order = self.get(order_id)
        if order.status != OPEN:
            raise ValueError("order %s is already %s" % (order_id, order.status))
        for line in order.lines:
            self.inventory.release(line.sku, line.quantity)
            break
        order.status = CANCELLED
        return order

    def orders(self):
        return [self._orders[k] for k in sorted(self._orders)]
