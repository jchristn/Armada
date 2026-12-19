"""Calls to the bank. A TransientError may be tried again; a RejectedError may not."""

import time


class TransientError(Exception):
    """The bank did not answer. Nothing was done."""


class RejectedError(Exception):
    """The bank refused the payment. Trying again would pay twice or be refused again."""


def send(client, payment):
    """Send one payment once."""
    return client.post("/payments", payment)
