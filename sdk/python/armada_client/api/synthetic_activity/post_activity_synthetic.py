from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.synthetic_activity_request import SyntheticActivityRequest
from ...models.synthetic_activity_result import SyntheticActivityResult
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: SyntheticActivityRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/activity/synthetic",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | SyntheticActivityResult:
    if response.status_code == 200:
        response_200 = SyntheticActivityResult.from_dict(response.json())

        return response_200

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: SyntheticActivityRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | SyntheticActivityResult:
    """Generate historical synthetic activity for screenshots

     Global admin only. Generates terminal missions, requests, events, read signals, and disabled
    screenshot Harbor metrics without executing work. Fixed profiles replay without overwriting existing
    records.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (SyntheticActivityRequest):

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
    body: SyntheticActivityRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | SyntheticActivityResult:
    """Generate historical synthetic activity for screenshots

     Global admin only. Generates terminal missions, requests, events, read signals, and disabled
    screenshot Harbor metrics without executing work. Fixed profiles replay without overwriting existing
    records.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (SyntheticActivityRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
