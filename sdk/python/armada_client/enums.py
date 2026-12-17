"""The base of every generated enum."""

from enum import StrEnum
from typing import Self


class OpenStrEnum(StrEnum):
    """
    Strings with known values. A minor release of the Admiral may add a value, so one this package does not know is not an
    error: it becomes a member without a name of its own that compares equal to its text.
    """

    @classmethod
    def _missing_(cls, value: object) -> Self | None:
        if not isinstance(value, str):
            return None
        member = str.__new__(cls, value)
        member._name_ = value
        member._value_ = value
        return member
