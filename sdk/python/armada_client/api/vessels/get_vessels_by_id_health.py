from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.vessel_health_detail import VesselHealthDetail


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/vessels/{id}/health".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> VesselHealthDetail:
    if response.status_code == 200:
        response_200 = VesselHealthDetail.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> VesselHealthDetail:
    """Get vessel health

     Returns the vessel's health row (effective statuses), raw findings, the number of outdated or
    vulnerable dependencies (DependencyCount), and overrides. Dependency rows are not embedded: page
    them with GET /api/v1/vessels/{id}/health/dependencies or POST .../health/dependencies/enumerate.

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
) -> VesselHealthDetail:
    """Get vessel health

     Returns the vessel's health row (effective statuses), raw findings, the number of outdated or
    vulnerable dependencies (DependencyCount), and overrides. Dependency rows are not embedded: page
    them with GET /api/v1/vessels/{id}/health/dependencies or POST .../health/dependencies/enumerate.

    Args:
        id (str): Vessel ID (vsl_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
