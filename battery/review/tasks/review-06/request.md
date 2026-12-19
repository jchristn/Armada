Original request for this change:

Add the role `auditor` to `ledger/access.py`. An auditor may read and export, and nothing else. Add `allowed_any(roles, right)`, which says whether any of the roles has the right.
