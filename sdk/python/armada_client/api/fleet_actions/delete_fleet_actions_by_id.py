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
        "url": "/api/v1/fleet-actions/{id}".format(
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
    """Delete a fleet action

     Deletes a fleet action. Built-in actions are soft-deleted so they are never re-seeded. Past runs
    keep their snapshot.

    Args:
        id (str): Fleet action ID (fac_ prefix)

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
    """Delete a fleet action

     Deletes a fleet action. Built-in actions are soft-deleted so they are never re-seeded. Past runs
    keep their snapshot.

    Args:
        id (str): Fleet action ID (fac_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
