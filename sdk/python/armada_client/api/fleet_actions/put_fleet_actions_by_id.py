from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.fleet_action import FleetAction
from ...models.fleet_action_upsert_request import FleetActionUpsertRequest


def _get_kwargs(
    id: str,
    *,
    body: FleetActionUpsertRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/fleet-actions/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> FleetAction:
    if response.status_code == 200:
        response_200 = FleetAction.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: FleetActionUpsertRequest,
) -> FleetAction:
    """Update a fleet action

     Partially updates a fleet action: only supplied fields change. Built-in actions can be edited. The
    command of a Command action and an applicability command are stored commands. Creating or changing a
    stored command takes a signed-in person with an elevation, at the Admiral and not through the
    remote-access Proxy: a token is refused (403 PersonOnly, ElevationRequired or AccountHeld). Where
    the command can run on the Admiral's own host, while it holds more than one tenant, server admins
    only (403 AdmiralHostAdminOnly). A change that sets no new command, and running a stored command
    later, are not held.

    Args:
        id (str): Fleet action ID (fac_ prefix)
        body (FleetActionUpsertRequest):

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
    body: FleetActionUpsertRequest,
) -> FleetAction:
    """Update a fleet action

     Partially updates a fleet action: only supplied fields change. Built-in actions can be edited. The
    command of a Command action and an applicability command are stored commands. Creating or changing a
    stored command takes a signed-in person with an elevation, at the Admiral and not through the
    remote-access Proxy: a token is refused (403 PersonOnly, ElevationRequired or AccountHeld). Where
    the command can run on the Admiral's own host, while it holds more than one tenant, server admins
    only (403 AdmiralHostAdminOnly). A change that sets no new command, and running a stored command
    later, are not held.

    Args:
        id (str): Fleet action ID (fac_ prefix)
        body (FleetActionUpsertRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
