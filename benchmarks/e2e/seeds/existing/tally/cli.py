"""Command line interface: python3 -m tally --data FILE COMMAND ..."""

import argparse
import sys

from tally.money import format_cents
from tally.orders import OrderService
from tally.store import Store


def _parse_lines(items):
    quantities = {}
    for item in items:
        if "=" not in item:
            raise ValueError("expected SKU=QTY, got %r" % (item,))
        sku, qty = item.split("=", 1)
        quantities[sku.strip().upper()] = quantities.get(sku.strip().upper(), 0) + int(qty)
    return quantities


def cmd_list(store, args, out):
    for product in store.catalog.products():
        out.write("%s\t%s\t%s\t%d\n" % (product.sku, product.name, format_cents(product.price_cents), store.inventory.available(product.sku)))
    return 0


def cmd_order(store, args, out):
    service = OrderService(store.catalog, store.inventory, store.tax_rate_percent)
    order = service.place_order(_parse_lines(args.lines))
    out.write("order %s\n" % order.order_id)
    out.write("subtotal %s\n" % format_cents(order.subtotal_cents))
    out.write("tax %s\n" % format_cents(order.tax_cents))
    out.write("total %s\n" % format_cents(order.total_cents))
    store.save(args.data)
    return 0


def build_parser():
    parser = argparse.ArgumentParser(prog="tally")
    parser.add_argument("--data", required=True, help="store JSON file")
    sub = parser.add_subparsers(dest="command", required=True)
    sub.add_parser("list", help="list products with available stock")
    order = sub.add_parser("order", help="place an order: SKU=QTY ...")
    order.add_argument("lines", nargs="+")
    return parser


def main(argv=None, out=None):
    out = out or sys.stdout
    args = build_parser().parse_args(argv)
    store = Store.load(args.data)
    handlers = {"list": cmd_list, "order": cmd_order}
    try:
        return handlers[args.command](store, args, out)
    except (ValueError, KeyError) as error:
        sys.stderr.write("error: %s\n" % (error,))
        return 2
