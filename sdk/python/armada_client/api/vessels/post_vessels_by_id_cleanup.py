from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.vessel_cleanup_request import VesselCleanupRequest
from ...models.vessel_cleanup_result import VesselCleanupResult


def _get_kwargs(
    id: str,
    *,
    body: VesselCleanupRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/vessels/{id}/cleanup".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> VesselCleanupResult:
    if response.status_code == 200:
        response_200 = VesselCleanupResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: VesselCleanupRequest,
) -> VesselCleanupResult:
    """Clean up vessel resources

     Remove the selected inventory resources (Keys from GET /cleanup). Each key is re-inventoried
    immediately before removal and removed only if it is still Safe; docks run first, then orphaned
    worktrees, then local branches. Remote branches, default branches, primary checkouts, and paths
    outside Armada's docks are never removed. Keys holds at most 1000 entries (more is 400
    CollectionLimitExceeded). Returns per-item Deleted/Skipped/Failed outcomes (one per distinct key)
    and the refreshed inventory summary; page the refreshed resources with GET .../cleanup/resources.

    Args:
        id (str): Vessel ID (vsl_ prefix)
        body (VesselCleanupRequest):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: VesselCleanupRequest,
) -> VesselCleanupResult:
    """Clean up vessel resources

     Remove the selected inventory resources (Keys from GET /cleanup). Each key is re-inventoried
    immediately before removal and removed only if it is still Safe; docks run first, then orphaned
    worktrees, then local branches. Remote branches, default branches, primary checkouts, and paths
    outside Armada's docks are never removed. Keys holds at most 1000 entries (more is 400
    CollectionLimitExceeded). Returns per-item Deleted/Skipped/Failed outcomes (one per distinct key)
    and the refreshed inventory summary; page the refreshed resources with GET .../cleanup/resources.

    Args:
        id (str): Vessel ID (vsl_ prefix)
        body (VesselCleanupRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
