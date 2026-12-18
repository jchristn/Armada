from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.black_box_gc_report import BlackBoxGcReport
from ...models.black_box_gc_run_request import BlackBoxGcRunRequest
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: BlackBoxGcRunRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/blackbox/gc",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> BlackBoxGcReport | IdempotentReplayNotice:
    if response.status_code == 200:
        response_200 = BlackBoxGcReport.from_dict(response.json())

        return response_200

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: BlackBoxGcRunRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> BlackBoxGcReport | IdempotentReplayNotice:
    """Run black box garbage collection now

     Runs one garbage collection pass (expiry, quotas, cascades, retried deletes, orphan sweep) and
    returns its report; dryRun true lists the candidate entries without deleting. Global admins only.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (BlackBoxGcRunRequest | Unset):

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
    body: BlackBoxGcRunRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> BlackBoxGcReport | IdempotentReplayNotice:
    """Run black box garbage collection now

     Runs one garbage collection pass (expiry, quotas, cascades, retried deletes, orphan sweep) and
    returns its report; dryRun true lists the candidate entries without deleting. Global admins only.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (BlackBoxGcRunRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
