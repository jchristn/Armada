from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.workspace_status_result import WorkspaceStatusResult


def _get_kwargs(
    vessel_id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/workspace/vessels/{vessel_id}/status".format(
            vessel_id=quote(str(vessel_id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> WorkspaceStatusResult:
    if response.status_code == 200:
        response_200 = WorkspaceStatusResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    vessel_id: str,
    *,
    client: ArmadaClient,
) -> WorkspaceStatusResult:
    """Get workspace status

     Returns high-level workspace status, git branch state, and the number of active missions
    (ActiveMissionCount). The active missions and their scoped files are paged with GET
    /api/v1/workspace/vessels/{vesselId}/active-missions.

    Args:
        vessel_id (str): Vessel ID (vsl_ prefix)

    """

    return client.call(
        _get_kwargs(
            vessel_id=vessel_id,
        ),
        _parse_response,
    )


async def asyncio(
    vessel_id: str,
    *,
    client: ArmadaClient,
) -> WorkspaceStatusResult:
    """Get workspace status

     Returns high-level workspace status, git branch state, and the number of active missions
    (ActiveMissionCount). The active missions and their scoped files are paged with GET
    /api/v1/workspace/vessels/{vesselId}/active-missions.

    Args:
        vessel_id (str): Vessel ID (vsl_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            vessel_id=vessel_id,
        ),
        _parse_response,
    )
