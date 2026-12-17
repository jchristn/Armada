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
