from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.mission import Mission
from ...models.mission_input import MissionInput


def _get_kwargs(
    *,
    body: MissionInput,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/missions",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Mission:
    if response.status_code == 201:
        response_201 = Mission.from_dict(response.json())

        return response_201

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: MissionInput,
) -> Mission:
    """Create a mission

     Creates and dispatches a new mission and always returns 201 with the Mission. If a vesselId is
    provided, the Admiral admits it to a captain (status Assigned) and sets up the worktree and launches
    the agent in the background; poll for InProgress. A mission no captain can take yet stays Pending,
    is retried automatically and carries an X-Armada-Warning header; GET /api/v1/missions/{id}/captain-
    selection explains a captain-selection wait. CaptainTarget (optional) picks a captain, any captain
    on a runtime login, or any captain of a runtime (with optional Model, Strategy and Strict); an
    invalid target is 400, and when it differs from RequestedCaptainId the target wins and the X-Armada-
    Captain-Target header says so.

    Args:
        body (MissionInput):

    """

    return client.call(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: MissionInput,
) -> Mission:
    """Create a mission

     Creates and dispatches a new mission and always returns 201 with the Mission. If a vesselId is
    provided, the Admiral admits it to a captain (status Assigned) and sets up the worktree and launches
    the agent in the background; poll for InProgress. A mission no captain can take yet stays Pending,
    is retried automatically and carries an X-Armada-Warning header; GET /api/v1/missions/{id}/captain-
    selection explains a captain-selection wait. CaptainTarget (optional) picks a captain, any captain
    on a runtime login, or any captain of a runtime (with optional Model, Strategy and Strict); an
    invalid target is 400, and when it differs from RequestedCaptainId the target wins and the X-Armada-
    Captain-Target header says so.

    Args:
        body (MissionInput):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
