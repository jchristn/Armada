from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.battery_pack_info import BatteryPackInfo


def _get_kwargs(
    pack_id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/battery/packs/{pack_id}/validate".format(
            pack_id=quote(str(pack_id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> BatteryPackInfo:
    if response.status_code == 200:
        response_200 = BatteryPackInfo.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    pack_id: str,
    *,
    client: ArmadaClient,
) -> BatteryPackInfo:
    """Validate battery pack

    Args:
        pack_id (str): Pack directory slug

    """

    return client.call(
        _get_kwargs(
            pack_id=pack_id,
        ),
        _parse_response,
    )


async def asyncio(
    pack_id: str,
    *,
    client: ArmadaClient,
) -> BatteryPackInfo:
    """Validate battery pack

    Args:
        pack_id (str): Pack directory slug

    """

    return await client.call_async(
        _get_kwargs(
            pack_id=pack_id,
        ),
        _parse_response,
    )
