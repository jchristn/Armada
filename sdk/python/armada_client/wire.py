"""Names and values as the Admiral writes them. Names of fields are PascalCase over REST and camelCase over the WebSocket."""

from collections.abc import Mapping
from datetime import UTC, datetime
from typing import Any
from urllib.parse import quote, urlencode


def camel_name(name: str) -> str:
    """The camelCase form of a field name, as .NET's JsonNamingPolicy.CamelCase makes it: "VesselId" is "vesselId"."""
    letters = list(name)
    for index, letter in enumerate(letters):
        if not letter.isupper():
            break
        if index > 0 and index + 1 < len(letters) and not letters[index + 1].isupper():
            break
        letters[index] = letter.lower()
    return "".join(letters)


def camel_names(*names: str) -> dict[str, str]:
    """The camelCase form of each field name to the name itself."""
    return {camel_name(name): name for name in names}


def utc_text(value: datetime) -> str:
    """
    A time in UTC with a Z, the one form every route of the Admiral takes. A time without a zone counts as local time, as
    everywhere in Python.
    """
    return value.astimezone(UTC).replace(tzinfo=None).isoformat() + "Z"


def query_text(parameters: Mapping[str, Any]) -> str:
    """A query string. A space is %20 in it, because the Admiral reads a plus sign as itself."""
    flat = {name: str(value).lower() if isinstance(value, bool) else value for name, value in parameters.items()}
    return urlencode(flat, quote_via=quote, safe="")
