from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.vessel_cleanup_inventory import VesselCleanupInventory


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/vessels/{id}/cleanup".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> VesselCleanupInventory:
    if response.status_code == 200:
        response_200 = VesselCleanupInventory.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> VesselCleanupInventory:
    """Vessel cleanup inventory

     Read-only inventory summary of the vessel's docks, orphaned worktrees, and Armada-managed local
    branches (armada/ prefix): ResourceCount, Safe/InUse/Unknown counts, and measured safe bytes. The
    resources are not embedded: page them with GET /api/v1/vessels/{id}/cleanup/resources or POST
    .../cleanup/resources/enumerate. Resources are inspected on the owning host; a disconnected Harbor
    makes its resources Unknown. Nothing is deleted.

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
) -> VesselCleanupInventory:
    """Vessel cleanup inventory

     Read-only inventory summary of the vessel's docks, orphaned worktrees, and Armada-managed local
    branches (armada/ prefix): ResourceCount, Safe/InUse/Unknown counts, and measured safe bytes. The
    resources are not embedded: page them with GET /api/v1/vessels/{id}/cleanup/resources or POST
    .../cleanup/resources/enumerate. Resources are inspected on the owning host; a disconnected Harbor
    makes its resources Unknown. Nothing is deleted.

    Args:
        id (str): Vessel ID (vsl_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
