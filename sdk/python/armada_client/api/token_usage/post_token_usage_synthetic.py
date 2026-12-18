from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.token_usage_synthetic_request import TokenUsageSyntheticRequest
from ...models.token_usage_synthetic_result import TokenUsageSyntheticResult
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: TokenUsageSyntheticRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/token-usage/synthetic",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | TokenUsageSyntheticResult:
    if response.status_code == 200:
        response_200 = TokenUsageSyntheticResult.from_dict(response.json())

        return response_200

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: TokenUsageSyntheticRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | TokenUsageSyntheticResult:
    """Import explicitly synthetic usage for screenshots

     Admin-only import of 1-500 historical simulated records. No inference calls or mission dispatch.
    Sources and ownership are assigned by the server; identical ordered batches are idempotent.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (TokenUsageSyntheticRequest):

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
    body: TokenUsageSyntheticRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | TokenUsageSyntheticResult:
    """Import explicitly synthetic usage for screenshots

     Admin-only import of 1-500 historical simulated records. No inference calls or mission dispatch.
    Sources and ownership are assigned by the server; identical ordered batches are idempotent.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (TokenUsageSyntheticRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
