from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.battery_pack_delete_result import BatteryPackDeleteResult


def _get_kwargs(
    pack_id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "delete",
        "url": "/api/v1/battery/packs/{pack_id}".format(
            pack_id=quote(str(pack_id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> BatteryPackDeleteResult:
    if response.status_code == 200:
        response_200 = BatteryPackDeleteResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    pack_id: str,
    *,
    client: ArmadaClient,
) -> BatteryPackDeleteResult:
    """Delete battery pack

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
) -> BatteryPackDeleteResult:
    """Delete battery pack

    Args:
        pack_id (str): Pack directory slug

    """

    return await client.call_async(
        _get_kwargs(
            pack_id=pack_id,
        ),
        _parse_response,
    )
