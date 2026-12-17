from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.planning_session_detail import PlanningSessionDetail
from ...models.planning_session_message_request import PlanningSessionMessageRequest


def _get_kwargs(
    id: str,
    *,
    body: PlanningSessionMessageRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/planning-sessions/{id}/messages".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> PlanningSessionDetail:
    if response.status_code == 200:
        response_200 = PlanningSessionDetail.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: PlanningSessionMessageRequest,
) -> PlanningSessionDetail:
    """Send a planning message

     Appends a user message to the planning transcript and launches the next planning turn.

    Args:
        id (str): Planning session ID (psn_ prefix)
        body (PlanningSessionMessageRequest):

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
    body: PlanningSessionMessageRequest,
) -> PlanningSessionDetail:
    """Send a planning message

     Appends a user message to the planning transcript and launches the next planning turn.

    Args:
        id (str): Planning session ID (psn_ prefix)
        body (PlanningSessionMessageRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
