from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.vessel_concurrency import VesselConcurrency


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/vessels/{id}/concurrency".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> VesselConcurrency:
    if response.status_code == 200:
        response_200 = VesselConcurrency.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> VesselConcurrency:
    """Get a vessel's concurrency

     Returns the vessel's voyage slots in use against MaxParallelVoyages, the voyages holding them with
    running and Pending counts, the Pending missions waiting on a recorded gate (longest first, at most
    100; WaitingCount is the total), and slot wait over the last 24 hours and 7 days (p50, p95 and max
    per mission, from recorded wait intervals). Callers who are not tenant administrators see only their
    own voyages and missions in the lists; the counts cover the whole vessel.

    Args:
        id (str): Vessel ID (vsl_ prefix)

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
) -> VesselConcurrency:
    """Get a vessel's concurrency

     Returns the vessel's voyage slots in use against MaxParallelVoyages, the voyages holding them with
    running and Pending counts, the Pending missions waiting on a recorded gate (longest first, at most
    100; WaitingCount is the total), and slot wait over the last 24 hours and 7 days (p50, p95 and max
    per mission, from recorded wait intervals). Callers who are not tenant administrators see only their
    own voyages and missions in the lists; the counts cover the whole vessel.

    Args:
        id (str): Vessel ID (vsl_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
