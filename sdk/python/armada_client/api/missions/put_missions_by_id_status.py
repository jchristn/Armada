from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.mission import Mission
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


def _parse_response(response: httpx2.Response) -> Mission:
    if response.status_code == 200:
        response_200 = Mission.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: StatusTransitionRequest,
) -> Mission:
    """Transition mission status

     Transitions a mission to a new status. Valid transitions: Pending->Assigned, Assigned->InProgress,
    InProgress->Testing/Review/Complete/Failed, Testing->Review/InProgress/Complete/Failed,
    Review->Complete/InProgress/Failed. Most states allow ->Cancelled.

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
) -> Mission:
    """Transition mission status

     Transitions a mission to a new status. Valid transitions: Pending->Assigned, Assigned->InProgress,
    InProgress->Testing/Review/Complete/Failed, Testing->Review/InProgress/Complete/Failed,
    Review->Complete/InProgress/Failed. Most states allow ->Cancelled.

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
