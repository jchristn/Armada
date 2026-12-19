"""Accounts of the ledger. Amounts are whole cents."""


class Account:
    """One account and its balance in cents."""

    def __init__(self, account_id, owner, balance=0):
        self.account_id = account_id
        self.owner = owner
        self.balance = balance
        self.entries = []

    def deposit(self, amount):
        """Add cents. The amount must be more than 0."""
        if amount <= 0:
            raise ValueError("amount must be more than 0")
        self.balance += amount
        self.entries.append(amount)

    def withdraw(self, amount):
        """Take cents. The balance never goes below 0."""
        if amount <= 0:
            raise ValueError("amount must be more than 0")
        if amount > self.balance:
            raise ValueError("insufficient funds")
        self.balance -= amount
        self.entries.append(-amount)
