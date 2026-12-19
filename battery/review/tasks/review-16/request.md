Original request for this change:

Add `undo()` to `Account` in `ledger/accounts.py`. It takes the last entry back, from the balance and from the entries, and returns it. With no entries it returns None. The balance never goes below 0: raise ValueError and change nothing.
