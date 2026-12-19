"""Storage of accounts in SQLite. Every read and write is limited to one tenant."""

import threading


class AccountStore:
    """Reads and writes accounts through one connection, which one thread may use at a time."""

    def __init__(self, connection):
        self._connection = connection
        self._lock = threading.Lock()

    def read(self, tenant_id, account_id):
        """The row of one account, or None."""
        with self._lock:
            cursor = self._connection.execute(
                "SELECT id, owner, balance FROM accounts WHERE tenant_id = ? AND id = ?",
                (tenant_id, account_id))
            return cursor.fetchone()

    def count(self, tenant_id):
        """How many accounts a tenant has."""
        with self._lock:
            cursor = self._connection.execute(
                "SELECT COUNT(*) FROM accounts WHERE tenant_id = ?", (tenant_id,))
            return cursor.fetchone()[0]
