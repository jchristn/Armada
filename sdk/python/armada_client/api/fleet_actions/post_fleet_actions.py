from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.fleet_action import FleetAction
from ...models.fleet_action_upsert_request import FleetActionUpsertRequest


def _get_kwargs(
    *,
    body: FleetActionUpsertRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/fleet-actions",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> FleetAction:
    if response.status_code == 201:
        response_201 = FleetAction.from_dict(response.json())

        return response_201

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: FleetActionUpsertRequest,
) -> FleetAction:
    """Create a fleet action

     Creates a Command or Mission fleet action. Command actions require tenant admin. Templates may use
    {{vessel.name}}, {{vessel.id}}, {{vessel.defaultBranch}}, {{vessel.workingDirectory}},
    {{vessel.buildCommand}} and {{health.summary}}; any other variable is rejected with 400.

    Args:
        body (FleetActionUpsertRequest):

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
    body: FleetActionUpsertRequest,
) -> FleetAction:
    """Create a fleet action

     Creates a Command or Mission fleet action. Command actions require tenant admin. Templates may use
    {{vessel.name}}, {{vessel.id}}, {{vessel.defaultBranch}}, {{vessel.workingDirectory}},
    {{vessel.buildCommand}} and {{health.summary}}; any other variable is rejected with 400.

    Args:
        body (FleetActionUpsertRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
