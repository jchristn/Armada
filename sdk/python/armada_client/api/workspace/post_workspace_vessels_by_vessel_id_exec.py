from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.workspace_exec_request import WorkspaceExecRequest
from ...models.workspace_exec_result import WorkspaceExecResult
from ...types import UNSET, Unset


def _get_kwargs(
    vessel_id: str,
    *,
    body: WorkspaceExecRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/workspace/vessels/{vessel_id}/exec".format(
            vessel_id=quote(str(vessel_id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | WorkspaceExecResult:
    if response.status_code == 200:
        response_200 = WorkspaceExecResult.from_dict(response.json())

        return response_200

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    vessel_id: str,
    *,
    client: ArmadaClient,
    body: WorkspaceExecRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | WorkspaceExecResult:
    """Run a command in the vessel workspace

     Executes a shell command in the vessel working tree (the in-browser dock terminal), bounded by a
    timeout. Tenant administrators only. The act of a signed-in person with an elevation, at the Admiral
    and not through the remote-access Proxy: a token is refused (403 PersonOnly, ElevationRequired or
    AccountHeld). On the Admiral's own host, while it holds more than one tenant, server admins only
    (403 AdmiralHostAdminOnly).

    Args:
        vessel_id (str): Vessel ID (vsl_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (WorkspaceExecRequest):

    """

    return client.call(
        _get_kwargs(
            vessel_id=vessel_id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )


async def asyncio(
    vessel_id: str,
    *,
    client: ArmadaClient,
    body: WorkspaceExecRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | WorkspaceExecResult:
    """Run a command in the vessel workspace

     Executes a shell command in the vessel working tree (the in-browser dock terminal), bounded by a
    timeout. Tenant administrators only. The act of a signed-in person with an elevation, at the Admiral
    and not through the remote-access Proxy: a token is refused (403 PersonOnly, ElevationRequired or
    AccountHeld). On the Admiral's own host, while it holds more than one tenant, server admins only
    (403 AdmiralHostAdminOnly).

    Args:
        vessel_id (str): Vessel ID (vsl_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (WorkspaceExecRequest):

    """

    return await client.call_async(
        _get_kwargs(
            vessel_id=vessel_id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
