from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.mission import Mission
from ...models.mission_landing_result import MissionLandingResult
from ...models.status_transition_request import StatusTransitionRequest


def _get_kwargs(
    id: str,
    *,
    body: StatusTransitionRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/missions/{id}/status".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Mission | MissionLandingResult:
    if response.status_code == 200:
        response_200 = Mission.from_dict(response.json())

        return response_200

    if response.status_code == 202:
        response_202 = MissionLandingResult.from_dict(response.json())

        return response_202

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: StatusTransitionRequest,
) -> Mission | MissionLandingResult:
    """Transition mission status

     Transitions a mission with the same landing checks as MCP transition_mission_status. Review with
    RequiresReview requires approval or denial; ordinary Review lifecycle transitions remain available.
    Manual Complete with landing mode None requires the commit on origin/TargetBranch (default: vessel
    default branch); verified work releases its dock and captain, otherwise 409. Asynchronous landing
    returns 202 with status=in_progress.

    Args:
        id (str): Mission ID (msn_ prefix)
        body (StatusTransitionRequest):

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
    body: StatusTransitionRequest,
) -> Mission | MissionLandingResult:
    """Transition mission status

     Transitions a mission with the same landing checks as MCP transition_mission_status. Review with
    RequiresReview requires approval or denial; ordinary Review lifecycle transitions remain available.
    Manual Complete with landing mode None requires the commit on origin/TargetBranch (default: vessel
    default branch); verified work releases its dock and captain, otherwise 409. Asynchronous landing
    returns 202 with status=in_progress.

    Args:
        id (str): Mission ID (msn_ prefix)
        body (StatusTransitionRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
