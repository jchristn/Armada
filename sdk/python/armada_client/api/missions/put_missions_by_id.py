from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.mission import Mission
from ...models.mission_input import MissionInput


def _get_kwargs(
    id: str,
    *,
    body: MissionInput,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/missions/{id}".format(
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
    body: MissionInput,
) -> Mission:
    """Update a mission

     Updates an existing mission by ID. Title, description, priority, vessel, voyage, branch, pull
    request URL and parent mission take the values of the body, so send the whole mission: one left out
    goes back to its default. EmployeeId, EmployeeName or employee (an id or a name) and Duty change who
    does the work; left out or null they stay, and a duty alone goes to the built-in employee for it. An
    employee that is unknown, retired or without the duty is 400, and another employee or duty on a
    mission that has started is 409. workerEnvelope: omitted or null keeps the stored envelope, {}
    clears it; a changed envelope may only tighten the vessel default (400 otherwise) and only while the
    mission is Pending or Assigned and not started (409 otherwise).

    Args:
        id (str): Mission ID (msn_ prefix)
        body (MissionInput):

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
    body: MissionInput,
) -> Mission:
    """Update a mission

     Updates an existing mission by ID. Title, description, priority, vessel, voyage, branch, pull
    request URL and parent mission take the values of the body, so send the whole mission: one left out
    goes back to its default. EmployeeId, EmployeeName or employee (an id or a name) and Duty change who
    does the work; left out or null they stay, and a duty alone goes to the built-in employee for it. An
    employee that is unknown, retired or without the duty is 400, and another employee or duty on a
    mission that has started is 409. workerEnvelope: omitted or null keeps the stored envelope, {}
    clears it; a changed envelope may only tighten the vessel default (400 otherwise) and only while the
    mission is Pending or Assigned and not started (409 otherwise).

    Args:
        id (str): Mission ID (msn_ prefix)
        body (MissionInput):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
