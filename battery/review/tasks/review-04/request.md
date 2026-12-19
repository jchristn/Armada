Original request for this change:

Add `send_with_retry(client, payment, attempts=3)` to `ledger/transport.py`. It tries again after a `TransientError`, with a pause that grows, and raises the last one when every attempt failed. Any other error is raised at once.
