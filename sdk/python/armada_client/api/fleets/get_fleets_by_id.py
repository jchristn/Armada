from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.fleet_detail_response import FleetDetailResponse


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/fleets/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> FleetDetailResponse:
    if response.status_code == 200:
        response_200 = FleetDetailResponse.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> FleetDetailResponse:
    """Get a fleet

     Returns a single fleet by ID with the number of vessels it holds in the caller's scope
    (VesselCount). The vessels are not embedded: page them with POST /api/v1/vessels/enumerate (or GET
    /api/v1/vessels) and fleetId.

    Args:
        id (str): Fleet ID (flt_ prefix)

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
) -> FleetDetailResponse:
    """Get a fleet

     Returns a single fleet by ID with the number of vessels it holds in the caller's scope
    (VesselCount). The vessels are not embedded: page them with POST /api/v1/vessels/enumerate (or GET
    /api/v1/vessels) and fleetId.

    Args:
        id (str): Fleet ID (flt_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
