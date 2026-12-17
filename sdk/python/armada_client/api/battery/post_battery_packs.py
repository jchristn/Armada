from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.battery_pack_detail import BatteryPackDetail
from ...models.battery_pack_edit_request import BatteryPackEditRequest


def _get_kwargs(
    *,
    body: BatteryPackEditRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/battery/packs",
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
    *,
    client: ArmadaClient,
    body: BatteryPackEditRequest,
) -> BatteryPackDetail:
    """Create battery pack

    Args:
        body (BatteryPackEditRequest):

    """

    return client.call(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: BatteryPackEditRequest,
) -> BatteryPackDetail:
    """Create battery pack

    Args:
        body (BatteryPackEditRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
