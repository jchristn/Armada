from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.fleet_action_run_request import FleetActionRunRequest
from ...models.fleet_action_run_start_result import FleetActionRunStartResult
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: FleetActionRunRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/fleet-actions/{id}/run".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> FleetActionRunStartResult | IdempotentReplayNotice:
    if response.status_code == 202:
        response_202 = FleetActionRunStartResult.from_dict(response.json())

        return response_202

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: FleetActionRunRequest,
    idempotency_key: str | Unset = UNSET,
) -> FleetActionRunStartResult | IdempotentReplayNotice:
    """Run a fleet action

     Starts a run of a saved action over the given vessels. Every vessel must belong to the caller's
    tenant or the whole request is rejected with 404. Returns 202 with the run id. A run of a Command
    action, or of one with an applicability command, runs commands on hosts. The act of a signed-in
    person with an elevation, at the Admiral and not through the remote-access Proxy: a token is refused
    (403 PersonOnly, ElevationRequired or AccountHeld). On the Admiral's own host, while it holds more
    than one tenant, server admins only (403 AdmiralHostAdminOnly).

    Args:
        id (str): Fleet action ID (fac_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (FleetActionRunRequest):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: FleetActionRunRequest,
    idempotency_key: str | Unset = UNSET,
) -> FleetActionRunStartResult | IdempotentReplayNotice:
    """Run a fleet action

     Starts a run of a saved action over the given vessels. Every vessel must belong to the caller's
    tenant or the whole request is rejected with 404. Returns 202 with the run id. A run of a Command
    action, or of one with an applicability command, runs commands on hosts. The act of a signed-in
    person with an elevation, at the Admiral and not through the remote-access Proxy: a token is refused
    (403 PersonOnly, ElevationRequired or AccountHeld). On the Admiral's own host, while it holds more
    than one tenant, server admins only (403 AdmiralHostAdminOnly).

    Args:
        id (str): Fleet action ID (fac_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (FleetActionRunRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
