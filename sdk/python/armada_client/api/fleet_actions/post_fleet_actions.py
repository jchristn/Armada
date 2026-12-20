from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.fleet_action import FleetAction
from ...models.fleet_action_upsert_request import FleetActionUpsertRequest
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: FleetActionUpsertRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/fleet-actions",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> FleetAction | IdempotentReplayNotice:
    if response.status_code == 201:
        response_201 = FleetAction.from_dict(response.json())

        return response_201

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: FleetActionUpsertRequest,
    idempotency_key: str | Unset = UNSET,
) -> FleetAction | IdempotentReplayNotice:
    """Create a fleet action

     Creates a Command or Mission fleet action. Command actions require tenant admin. Templates may use
    {{vessel.name}}, {{vessel.id}}, {{vessel.defaultBranch}}, {{vessel.workingDirectory}},
    {{vessel.buildCommand}} and {{health.summary}}; any other variable is rejected with 400. The command
    of a Command action and an applicability command are stored commands. Creating or changing a stored
    command takes a signed-in person with an elevation, at the Admiral and not through the remote-access
    Proxy: a token is refused (403 PersonOnly, ElevationRequired or AccountHeld). Where the command can
    run on the Admiral's own host, while it holds more than one tenant, server admins only (403
    AdmiralHostAdminOnly). A change that sets no new command, and running a stored command later, are
    not held.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (FleetActionUpsertRequest):

    """

    return client.call(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: FleetActionUpsertRequest,
    idempotency_key: str | Unset = UNSET,
) -> FleetAction | IdempotentReplayNotice:
    """Create a fleet action

     Creates a Command or Mission fleet action. Command actions require tenant admin. Templates may use
    {{vessel.name}}, {{vessel.id}}, {{vessel.defaultBranch}}, {{vessel.workingDirectory}},
    {{vessel.buildCommand}} and {{health.summary}}; any other variable is rejected with 400. The command
    of a Command action and an applicability command are stored commands. Creating or changing a stored
    command takes a signed-in person with an elevation, at the Admiral and not through the remote-access
    Proxy: a token is refused (403 PersonOnly, ElevationRequired or AccountHeld). Where the command can
    run on the Admiral's own host, while it holds more than one tenant, server admins only (403
    AdmiralHostAdminOnly). A change that sets no new command, and running a stored command later, are
    not held.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (FleetActionUpsertRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
