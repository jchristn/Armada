from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.storage_refresh_request import StorageRefreshRequest
from ...models.storage_snapshot import StorageSnapshot
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: StorageRefreshRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/storage/refresh",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | StorageSnapshot:
    if response.status_code == 202:
        response_202 = StorageSnapshot.from_dict(response.json())

        return response_202

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: StorageRefreshRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | StorageSnapshot:
    """Request background storage collection

     Global administrators only. Optional JSON body: {"exactCounts":false}. Concurrent requests coalesce.
    Exact counts scan database tables with timeouts. Returns immediately; poll GET /api/v1/storage for
    results. Harbor reports arrive on their own collection cadence.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (StorageRefreshRequest | Unset):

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
    body: StorageRefreshRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | StorageSnapshot:
    """Request background storage collection

     Global administrators only. Optional JSON body: {"exactCounts":false}. Concurrent requests coalesce.
    Exact counts scan database tables with timeouts. Returns immediately; poll GET /api/v1/storage for
    results. Harbor reports arrive on their own collection cadence.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (StorageRefreshRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
