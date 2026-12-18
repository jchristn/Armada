from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.black_box_backfill_request import BlackBoxBackfillRequest
from ...models.black_box_backfill_result import BlackBoxBackfillResult
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: BlackBoxBackfillRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/blackbox/backfill",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> BlackBoxBackfillResult | IdempotentReplayNotice:
    if response.status_code == 200:
        response_200 = BlackBoxBackfillResult.from_dict(response.json())

        return response_200

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: BlackBoxBackfillRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> BlackBoxBackfillResult | IdempotentReplayNotice:
    """Backfill black box entries

     Captures entries (CaptureMode Backfill) for failed missions and voyages that have none, updated
    since since (optional), up to maxSubjects (default 1000), and re-queues entries whose enrichment did
    not finish. Global admins only.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (BlackBoxBackfillRequest | Unset):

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
    body: BlackBoxBackfillRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> BlackBoxBackfillResult | IdempotentReplayNotice:
    """Backfill black box entries

     Captures entries (CaptureMode Backfill) for failed missions and voyages that have none, updated
    since since (optional), up to maxSubjects (default 1000), and re-queues entries whose enrichment did
    not finish. Global admins only.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (BlackBoxBackfillRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
