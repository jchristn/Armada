from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.battery_pack_detail import BatteryPackDetail
from ...models.battery_pack_edit_request import BatteryPackEditRequest
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: BatteryPackEditRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/battery/packs",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> BatteryPackDetail | IdempotentReplayNotice:
    if response.status_code == 200:
        response_200 = BatteryPackDetail.from_dict(response.json())

        return response_200

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: BatteryPackEditRequest,
    idempotency_key: str | Unset = UNSET,
) -> BatteryPackDetail | IdempotentReplayNotice:
    """Create battery pack

     Creates a server-wide pack with its manifest. Global admins. The toolchain probes, stage checks and
    grader commands of a manifest are stored commands. Creating or changing a stored command takes a
    signed-in person with an elevation, at the Admiral and not through the remote-access Proxy: a token
    is refused (403 PersonOnly, ElevationRequired or AccountHeld). Where the command can run on the
    Admiral's own host, while it holds more than one tenant, server admins only (403
    AdmiralHostAdminOnly). A change that sets no new command, and running a stored command later, are
    not held.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (BatteryPackEditRequest):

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
    body: BatteryPackEditRequest,
    idempotency_key: str | Unset = UNSET,
) -> BatteryPackDetail | IdempotentReplayNotice:
    """Create battery pack

     Creates a server-wide pack with its manifest. Global admins. The toolchain probes, stage checks and
    grader commands of a manifest are stored commands. Creating or changing a stored command takes a
    signed-in person with an elevation, at the Admiral and not through the remote-access Proxy: a token
    is refused (403 PersonOnly, ElevationRequired or AccountHeld). Where the command can run on the
    Admiral's own host, while it holds more than one tenant, server admins only (403
    AdmiralHostAdminOnly). A change that sets no new command, and running a stored command later, are
    not held.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (BatteryPackEditRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
