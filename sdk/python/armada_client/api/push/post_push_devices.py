from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.push_device import PushDevice
from ...models.push_device_register_request import PushDeviceRegisterRequest
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: PushDeviceRegisterRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/push/devices",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | PushDevice:
    if response.status_code == 200:
        response_200 = PushDevice.from_dict(response.json())

        return response_200

    if response.status_code == 201:
        response_201 = PushDevice.from_dict(response.json())

        return response_201

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: PushDeviceRegisterRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | PushDevice:
    """Register or refresh a push device

     Registers the calling user's mobile device for push notifications, keyed by its Expo push token
    (idempotent: a known token is refreshed and reactivated, 200; a new token is created, 201). A token
    previously registered by another user or tenant is deleted there and registered for the caller as a
    new device with a new id and fresh categories (201). Registering or reactivating a device beyond
    Push.MaxDevicesPerUser active devices deactivates the caller's least recently seen active devices.
    Platform (Ios, Android) and ExpoPushToken are required; DeviceName, AppVersion, Locale, and
    Categories are optional (Categories null keeps the device's categories, or uses Push.Categories for
    a new device). Captain sessions cannot register (403). The token is masked in the response.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (PushDeviceRegisterRequest):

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
    body: PushDeviceRegisterRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | PushDevice:
    """Register or refresh a push device

     Registers the calling user's mobile device for push notifications, keyed by its Expo push token
    (idempotent: a known token is refreshed and reactivated, 200; a new token is created, 201). A token
    previously registered by another user or tenant is deleted there and registered for the caller as a
    new device with a new id and fresh categories (201). Registering or reactivating a device beyond
    Push.MaxDevicesPerUser active devices deactivates the caller's least recently seen active devices.
    Platform (Ios, Android) and ExpoPushToken are required; DeviceName, AppVersion, Locale, and
    Categories are optional (Categories null keeps the device's categories, or uses Push.Categories for
    a new device). Captain sessions cannot register (403). The token is masked in the response.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (PushDeviceRegisterRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
