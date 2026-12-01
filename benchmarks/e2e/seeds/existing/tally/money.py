"""Amounts are integer cents everywhere; these helpers convert at the edges."""

from decimal import Decimal, ROUND_HALF_UP, InvalidOperation


def to_cents(text):
    """Parse a decimal amount such as "12.5" or "3" into integer cents (half up)."""
    try:
        value = Decimal(str(text).strip())
    except InvalidOperation:
        raise ValueError("not an amount: %r" % (text,))
    if value < 0:
        raise ValueError("amount cannot be negative: %r" % (text,))
    return int((value * 100).quantize(Decimal("1"), rounding=ROUND_HALF_UP))


def format_cents(cents):
    """Format integer cents as a string with two decimals, e.g. 1234 -> "12.34"."""
    sign = "-" if cents < 0 else ""
    cents = abs(int(cents))
    return "%s%d.%02d" % (sign, cents // 100, cents % 100)


def percent_of(cents, percent):
    """Return percent of an amount in cents, rounded half up to a whole cent."""
    value = Decimal(int(cents)) * Decimal(str(percent)) / Decimal(100)
    return int(value.quantize(Decimal("1"), rounding=ROUND_HALF_UP))
