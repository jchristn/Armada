from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.voyage_delete_result import VoyageDeleteResult


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "delete",
        "url": "/api/v1/voyages/{id}/purge".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> VoyageDeleteResult:
    if response.status_code == 200:
        response_200 = VoyageDeleteResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> VoyageDeleteResult:
    """Permanently delete a voyage

     Permanently deletes a voyage and all its associated missions from the database. This cannot be
    undone. Blocked if voyage is Open/InProgress or has active missions.

    Args:
        id (str): Voyage ID (vyg_ prefix)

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
) -> VoyageDeleteResult:
    """Permanently delete a voyage

     Permanently deletes a voyage and all its associated missions from the database. This cannot be
    undone. Blocked if voyage is Open/InProgress or has active missions.

    Args:
        id (str): Voyage ID (vyg_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
