from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.push_device import PushDevice
from ...models.push_device_update_request import PushDeviceUpdateRequest


def _get_kwargs(
    id: str,
    *,
    body: PushDeviceUpdateRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/push/devices/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> PushDevice:
    if response.status_code == 200:
        response_200 = PushDevice.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: PushDeviceUpdateRequest,
) -> PushDevice:
    """Update a push device

     Updates the device name and/or enabled categories (omitted fields are kept; an empty Categories list
    mutes the device). Allowed for the owner, tenant admins of the device's tenant, and global admins;
    404 otherwise.

    Args:
        id (str): Device ID (pdv_ prefix)
        body (PushDeviceUpdateRequest):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: PushDeviceUpdateRequest,
) -> PushDevice:
    """Update a push device

     Updates the device name and/or enabled categories (omitted fields are kept; an empty Categories list
    mutes the device). Allowed for the owner, tenant admins of the device's tenant, and global admins;
    404 otherwise.

    Args:
        id (str): Device ID (pdv_ prefix)
        body (PushDeviceUpdateRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
