from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_usage_snapshot_view import EnumerationResultOfUsageSnapshotView
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.usage_capture_args import UsageCaptureArgs
from ...models.usage_capture_receipt import UsageCaptureReceipt
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: UsageCaptureArgs | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/captains/{id}/usage/capture".format(
            id=quote(str(id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(
    response: httpx2.Response,
) -> EnumerationResultOfUsageSnapshotView | IdempotentReplayNotice | UsageCaptureReceipt:
    if response.status_code == 200:
        response_200 = EnumerationResultOfUsageSnapshotView.from_dict(response.json())

        return response_200

    if response.status_code == 202:
        response_202 = UsageCaptureReceipt.from_dict(response.json())

        return response_202

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: UsageCaptureArgs | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> EnumerationResultOfUsageSnapshotView | IdempotentReplayNotice | UsageCaptureReceipt:
    """Capture captain account usage

    Args:
        id (str): Captain identifier
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (UsageCaptureArgs | Unset):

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
    body: UsageCaptureArgs | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> EnumerationResultOfUsageSnapshotView | IdempotentReplayNotice | UsageCaptureReceipt:
    """Capture captain account usage

    Args:
        id (str): Captain identifier
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (UsageCaptureArgs | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
