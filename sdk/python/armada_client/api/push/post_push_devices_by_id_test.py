from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.push_test_result import PushTestResult
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/push/devices/{id}/test".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | PushTestResult:
    if response.status_code == 200:
        response_200 = PushTestResult.from_dict(response.json())

        return response_200

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | PushTestResult:
    """Send a test push

     Sends a test notification to the device now and returns the outcome: Sent (accepted by the Expo Push
    Service, with its ticket id), Disabled (Push.Enabled is false), DeviceInactive, DeviceNotRegistered
    (the device was deactivated), RateLimited, or Failed. Ignores categories and deduplication; counts
    toward the per-user rate limit. Allowed for the owner, tenant admins of the device's tenant, and
    global admins; 404 otherwise.

    Args:
        id (str): Device ID (pdv_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.

    """

    return client.call(
        _get_kwargs(
            id=id,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | PushTestResult:
    """Send a test push

     Sends a test notification to the device now and returns the outcome: Sent (accepted by the Expo Push
    Service, with its ticket id), Disabled (Push.Enabled is false), DeviceInactive, DeviceNotRegistered
    (the device was deactivated), RateLimited, or Failed. Ignores categories and deduplication; counts
    toward the per-user rate limit. Allowed for the owner, tenant admins of the device's tenant, and
    global admins; 404 otherwise.

    Args:
        id (str): Device ID (pdv_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
