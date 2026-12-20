from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.battery_pack_detail import BatteryPackDetail
from ...models.battery_pack_edit_request import BatteryPackEditRequest


def _get_kwargs(
    pack_id: str,
    *,
    body: BatteryPackEditRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/battery/packs/{pack_id}/manifest".format(
            pack_id=quote(str(pack_id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> BatteryPackDetail:
    if response.status_code == 200:
        response_200 = BatteryPackDetail.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    pack_id: str,
    *,
    client: ArmadaClient,
    body: BatteryPackEditRequest,
) -> BatteryPackDetail:
    """Update battery pack manifest

     Saves the manifest, even with validation errors. Global admins. The toolchain probes, stage checks
    and grader commands of a manifest are stored commands. Creating or changing a stored command takes a
    signed-in person with an elevation, at the Admiral and not through the remote-access Proxy: a token
    is refused (403 PersonOnly, ElevationRequired or AccountHeld). Where the command can run on the
    Admiral's own host, while it holds more than one tenant, server admins only (403
    AdmiralHostAdminOnly). A change that sets no new command, and running a stored command later, are
    not held.

    Args:
        pack_id (str): Pack directory slug
        body (BatteryPackEditRequest):

    """

    return client.call(
        _get_kwargs(
            pack_id=pack_id,
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    pack_id: str,
    *,
    client: ArmadaClient,
    body: BatteryPackEditRequest,
) -> BatteryPackDetail:
    """Update battery pack manifest

     Saves the manifest, even with validation errors. Global admins. The toolchain probes, stage checks
    and grader commands of a manifest are stored commands. Creating or changing a stored command takes a
    signed-in person with an elevation, at the Admiral and not through the remote-access Proxy: a token
    is refused (403 PersonOnly, ElevationRequired or AccountHeld). Where the command can run on the
    Admiral's own host, while it holds more than one tenant, server admins only (403
    AdmiralHostAdminOnly). A change that sets no new command, and running a stored command later, are
    not held.

    Args:
        pack_id (str): Pack directory slug
        body (BatteryPackEditRequest):

    """

    return await client.call_async(
        _get_kwargs(
            pack_id=pack_id,
            body=body,
        ),
        _parse_response,
    )
