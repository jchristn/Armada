from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.black_box_storage_migration_job import BlackBoxStorageMigrationJob
from ...models.black_box_storage_migration_request import BlackBoxStorageMigrationRequest
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: BlackBoxStorageMigrationRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/blackbox/storage/migrate",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> BlackBoxStorageMigrationJob | IdempotentReplayNotice:
    if response.status_code == 200:
        response_200 = BlackBoxStorageMigrationJob.from_dict(response.json())

        return response_200

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: BlackBoxStorageMigrationRequest,
    idempotency_key: str | Unset = UNSET,
) -> BlackBoxStorageMigrationJob | IdempotentReplayNotice:
    """Start a black box storage migration

     Starts a resumable job that copies every entry's objects to another storage target, verifies them,
    switches the entry and optionally deletes the source. Returns the job; poll GET
    /api/v1/blackbox/storage/migrations/{id}. Global admins only. 400 InvalidArgument for an unknown or
    misconfigured target or the same source and target; 409 while another migration is running; 503
    BlackBoxStoreUnavailable when the target store is not healthy.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (BlackBoxStorageMigrationRequest):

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
    body: BlackBoxStorageMigrationRequest,
    idempotency_key: str | Unset = UNSET,
) -> BlackBoxStorageMigrationJob | IdempotentReplayNotice:
    """Start a black box storage migration

     Starts a resumable job that copies every entry's objects to another storage target, verifies them,
    switches the entry and optionally deletes the source. Returns the job; poll GET
    /api/v1/blackbox/storage/migrations/{id}. Global admins only. 400 InvalidArgument for an unknown or
    misconfigured target or the same source and target; 409 while another migration is running; 503
    BlackBoxStoreUnavailable when the target store is not healthy.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (BlackBoxStorageMigrationRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
