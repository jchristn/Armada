from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.voyage_progress import VoyageProgress
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    include_blockers: bool | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["includeBlockers"] = include_blockers

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/voyages/{id}".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> VoyageProgress:
    if response.status_code == 200:
        response_200 = VoyageProgress.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    include_blockers: bool | Unset = UNSET,
) -> VoyageProgress:
    """Get a voyage

     Returns a voyage with counts of its missions (VoyageProgress: TotalMissions, CompletedMissions,
    FailedMissions, InProgressMissions, MissionCountsByStatus, VesselId, VesselCount). The missions are
    not embedded: read them one page at a time with GET /api/v1/missions?voyageId= or POST
    /api/v1/missions/enumerate with VoyageId; a Pending mission's AssignmentBlocker comes from GET
    /api/v1/missions/{id}. With includeBlockers=true the voyage carries Blockers (VoyageBlockerReport,
    as GET /api/v1/voyages/{id}/blockers).

    Args:
        id (str): Voyage ID (vyg_ prefix)
        include_blockers (bool | Unset): true to add Blockers (VoyageBlockerReport)

    """

    return client.call(
        _get_kwargs(
            id=id,
            include_blockers=include_blockers,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    include_blockers: bool | Unset = UNSET,
) -> VoyageProgress:
    """Get a voyage

     Returns a voyage with counts of its missions (VoyageProgress: TotalMissions, CompletedMissions,
    FailedMissions, InProgressMissions, MissionCountsByStatus, VesselId, VesselCount). The missions are
    not embedded: read them one page at a time with GET /api/v1/missions?voyageId= or POST
    /api/v1/missions/enumerate with VoyageId; a Pending mission's AssignmentBlocker comes from GET
    /api/v1/missions/{id}. With includeBlockers=true the voyage carries Blockers (VoyageBlockerReport,
    as GET /api/v1/voyages/{id}/blockers).

    Args:
        id (str): Voyage ID (vyg_ prefix)
        include_blockers (bool | Unset): true to add Blockers (VoyageBlockerReport)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            include_blockers=include_blockers,
        ),
        _parse_response,
    )
