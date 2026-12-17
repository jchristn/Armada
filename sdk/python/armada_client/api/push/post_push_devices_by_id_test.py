from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.push_test_result import PushTestResult


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/push/devices/{id}/test".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> PushTestResult:
    if response.status_code == 200:
        response_200 = PushTestResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> PushTestResult:
    """Send a test push

     Sends a test notification to the device now and returns the outcome: Sent (accepted by the Expo Push
    Service, with its ticket id), Disabled (Push.Enabled is false), DeviceInactive, DeviceNotRegistered
    (the device was deactivated), RateLimited, or Failed. Ignores categories and deduplication; counts
    toward the per-user rate limit. Allowed for the owner, tenant admins of the device's tenant, and
    global admins; 404 otherwise.

    Args:
        id (str): Device ID (pdv_ prefix)

    """

    return client.call(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
) -> PushTestResult:
    """Send a test push

     Sends a test notification to the device now and returns the outcome: Sent (accepted by the Expo Push
    Service, with its ticket id), Disabled (Push.Enabled is false), DeviceInactive, DeviceNotRegistered
    (the device was deactivated), RateLimited, or Failed. Ignores categories and deduplication; counts
    toward the per-user rate limit. Allowed for the owner, tenant admins of the device's tenant, and
    global admins; 404 otherwise.

    Args:
        id (str): Device ID (pdv_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
