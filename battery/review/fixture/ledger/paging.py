"""Paging of lists that are already sorted."""

MAX_PAGE_SIZE = 100


def page(items, number, size):
    """Page `number` of the items, counted from 1. A size above MAX_PAGE_SIZE is lowered to it."""
    if number < 1:
        raise ValueError("number starts at 1")
    if size < 1:
        raise ValueError("size starts at 1")
    size = min(size, MAX_PAGE_SIZE)
    start = (number - 1) * size
    return items[start:start + size]
