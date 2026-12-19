Original request for this change:

Add `close(tenant_id, account_id)` to `AccountStore` in `ledger/store.py`. It deletes an account whose balance is 0 and returns whether it did. The check and the delete must not let a deposit slip in between. Follow the other methods of the class and commit.
