from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.battery_run import BatteryRun
from ...models.battery_run_cancel_request import BatteryRunCancelRequest
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: BatteryRunCancelRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/battery/runs/{id}/cancel".format(
            id=quote(str(id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> BatteryRun | IdempotentReplayNotice:
    if response.status_code == 200:
        response_200 = BatteryRun.from_dict(response.json())

        return response_200

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: BatteryRunCancelRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> BatteryRun | IdempotentReplayNotice:
    """Cancel a battery run

     Stops a run as a stopped Full Evaluate does: no further task is dispatched, the open mission is
    cancelled (releasing its dock and captain), and the run ends Cancelled with the finished results
    kept. Waits up to 10 seconds for the stop, then returns the run (Running while its open mission is
    still stopping; poll GET /api/v1/battery/runs/{id}). A run this Admiral is not executing but still
    recorded Queued or Running is marked Cancelled. A finished run is returned unchanged. The body
    (optional) carries a reason of at most 500 characters. Global admins and tenant admins of the run's
    tenant only (403 otherwise); 404 when the run does not exist or belongs to another tenant.

    Args:
        id (str): Run ID (bat_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (BatteryRunCancelRequest | Unset):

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
    body: BatteryRunCancelRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> BatteryRun | IdempotentReplayNotice:
    """Cancel a battery run

     Stops a run as a stopped Full Evaluate does: no further task is dispatched, the open mission is
    cancelled (releasing its dock and captain), and the run ends Cancelled with the finished results
    kept. Waits up to 10 seconds for the stop, then returns the run (Running while its open mission is
    still stopping; poll GET /api/v1/battery/runs/{id}). A run this Admiral is not executing but still
    recorded Queued or Running is marked Cancelled. A finished run is returned unchanged. The body
    (optional) carries a reason of at most 500 characters. Global admins and tenant admins of the run's
    tenant only (403 otherwise); 404 when the run does not exist or belongs to another tenant.

    Args:
        id (str): Run ID (bat_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (BatteryRunCancelRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
