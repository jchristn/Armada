from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_query import EnumerationQuery
from ...models.enumeration_result_of_workspace_active_mission import EnumerationResultOfWorkspaceActiveMission
from ...types import UNSET, Unset


def _get_kwargs(
    vessel_id: str,
    *,
    body: EnumerationQuery | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/workspace/vessels/{vessel_id}/active-missions/enumerate".format(
            vessel_id=quote(str(vessel_id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfWorkspaceActiveMission:
    if response.status_code == 200:
        response_200 = EnumerationResultOfWorkspaceActiveMission.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    vessel_id: str,
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
) -> EnumerationResultOfWorkspaceActiveMission:
    """Enumerate workspace active missions

     POST form of GET /api/v1/workspace/vessels/{vesselId}/active-missions: the EnumerationQuery
    (maxResults, skip, continuationToken) comes from the body, and querystring values override it.

    Args:
        vessel_id (str): Vessel ID (vsl_ prefix)
        body (EnumerationQuery | Unset):

    """

    return client.call(
        _get_kwargs(
            vessel_id=vessel_id,
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    vessel_id: str,
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
) -> EnumerationResultOfWorkspaceActiveMission:
    """Enumerate workspace active missions

     POST form of GET /api/v1/workspace/vessels/{vesselId}/active-missions: the EnumerationQuery
    (maxResults, skip, continuationToken) comes from the body, and querystring values override it.

    Args:
        vessel_id (str): Vessel ID (vsl_ prefix)
        body (EnumerationQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            vessel_id=vessel_id,
            body=body,
        ),
        _parse_response,
    )
