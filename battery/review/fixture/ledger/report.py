"""Reports read from CSV exports with the columns account, date (YYYY-MM-DD) and cents."""

import csv


def rows(path):
    """Every row of an export, as a dict."""
    with open(path, newline="", encoding="utf-8") as handle:
        return list(csv.DictReader(handle))
