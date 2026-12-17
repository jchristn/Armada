from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "delete",
        "url": "/api/v1/failure-cause-rules/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> None:
    if response.status_code == 204:
        return None

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> None:
    """Delete a failure-cause rule

     Rules for every tenant and built-in rules need a global admin (403 otherwise). A deleted built-in
    rule is stored again the next time the Admiral starts, because seeding restores every missing built-
    in by name; disable a built-in (enabled false) to keep it out of classification for good.

    Args:
        id (str): Rule ID (fcr_ prefix)

    """

    return client.call(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
) -> None:
    """Delete a failure-cause rule

     Rules for every tenant and built-in rules need a global admin (403 otherwise). A deleted built-in
    rule is stored again the next time the Admiral starts, because seeding restores every missing built-
    in by name; disable a built-in (enabled false) to keep it out of classification for good.

    Args:
        id (str): Rule ID (fcr_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
