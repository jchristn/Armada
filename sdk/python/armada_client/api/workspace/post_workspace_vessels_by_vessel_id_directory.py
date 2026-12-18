from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.workspace_create_directory_request import WorkspaceCreateDirectoryRequest
from ...models.workspace_operation_result import WorkspaceOperationResult
from ...types import UNSET, Unset


def _get_kwargs(
    vessel_id: str,
    *,
    body: WorkspaceCreateDirectoryRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/workspace/vessels/{vessel_id}/directory".format(
            vessel_id=quote(str(vessel_id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | WorkspaceOperationResult:
    if response.status_code == 201:
        response_201 = WorkspaceOperationResult.from_dict(response.json())

        return response_201

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    vessel_id: str,
    *,
    client: ArmadaClient,
    body: WorkspaceCreateDirectoryRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | WorkspaceOperationResult:
    """Create one workspace directory

     Creates a directory inside the vessel working tree.

    Args:
        vessel_id (str): Vessel ID (vsl_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (WorkspaceCreateDirectoryRequest):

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
    body: WorkspaceCreateDirectoryRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | WorkspaceOperationResult:
    """Create one workspace directory

     Creates a directory inside the vessel working tree.

    Args:
        vessel_id (str): Vessel ID (vsl_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (WorkspaceCreateDirectoryRequest):

    """

    return await client.call_async(
        _get_kwargs(
            vessel_id=vessel_id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
