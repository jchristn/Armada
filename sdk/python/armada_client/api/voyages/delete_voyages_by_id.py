from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.voyage_cancel_result import VoyageCancelResult


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "delete",
        "url": "/api/v1/voyages/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> VoyageCancelResult:
    if response.status_code == 200:
        response_200 = VoyageCancelResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> VoyageCancelResult:
    """Cancel a voyage

     Cancels a voyage and its Pending, Assigned, and Blocked missions. Returns the voyage with
    CancelledMissions and NotCancelledMissions counts (and FirstNotCancelledReason), and names the
    missions that go on (ContinuingMissions, Continuing); which missions remain is read through the
    missions enumeration filtered by voyageId and status.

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
) -> VoyageCancelResult:
    """Cancel a voyage

     Cancels a voyage and its Pending, Assigned, and Blocked missions. Returns the voyage with
    CancelledMissions and NotCancelledMissions counts (and FirstNotCancelledReason), and names the
    missions that go on (ContinuingMissions, Continuing); which missions remain is read through the
    missions enumeration filtered by voyageId and status.

    Args:
        id (str): Voyage ID (vyg_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
