# tally

A small order and inventory library with a command line front end. Standard library only (Python 3.10+).

```
python3 -m tally --data store.json list
python3 -m tally --data store.json order WIDGET=2 GADGET=1
```

Run the tests with `python3 -m unittest discover -s tests -t .`

## Layout

| Module | Responsibility |
|---|---|
| `tally/money.py` | Parse and format amounts held as integer cents |
| `tally/catalog.py` | Products and the catalog |
| `tally/inventory.py` | Stock on hand and reservations |
| `tally/orders.py` | Placing and cancelling orders, totals and tax |
| `tally/store.py` | Loading and saving a store from a JSON file |
| `tally/cli.py` | Command line interface |
