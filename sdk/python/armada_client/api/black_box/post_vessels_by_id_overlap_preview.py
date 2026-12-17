from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.mission_overlap_preview import MissionOverlapPreview
from ...models.mission_overlap_preview_request import MissionOverlapPreviewRequest


def _get_kwargs(
    id: str,
    *,
    body: MissionOverlapPreviewRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/vessels/{id}/overlap-preview".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> MissionOverlapPreview:
    if response.status_code == 200:
        response_200 = MissionOverlapPreview.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: MissionOverlapPreviewRequest,
) -> MissionOverlapPreview:
    """Preview a mission's overlaps

     Estimates the files a mission is about to touch (its scoped-files directive and the repository paths
    its brief names that exist in the vessel) and compares them with the vessel's active missions (their
    scoped files, brief paths, recent path commits, diff or branch), its black box conflict hotspots and
    the directories active missions reserve. Returns the likely files (first 200), up to 50 warnings
    strongest first, the mission dispatch would be chained after when the vessel has
    serializeOverlappingMissions, and the brief lint findings. Nothing is dispatched or changed.

    Args:
        id (str): Vessel ID (vsl_ prefix)
        body (MissionOverlapPreviewRequest):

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
    body: MissionOverlapPreviewRequest,
) -> MissionOverlapPreview:
    """Preview a mission's overlaps

     Estimates the files a mission is about to touch (its scoped-files directive and the repository paths
    its brief names that exist in the vessel) and compares them with the vessel's active missions (their
    scoped files, brief paths, recent path commits, diff or branch), its black box conflict hotspots and
    the directories active missions reserve. Returns the likely files (first 200), up to 50 warnings
    strongest first, the mission dispatch would be chained after when the vessel has
    serializeOverlappingMissions, and the brief lint findings. Nothing is dispatched or changed.

    Args:
        id (str): Vessel ID (vsl_ prefix)
        body (MissionOverlapPreviewRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
