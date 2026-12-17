from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.battery_pack_text_file import BatteryPackTextFile
from ...types import UNSET


def _get_kwargs(
    pack_id: str,
    *,
    path: str,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["path"] = path

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/battery/packs/{pack_id}/files".format(
            pack_id=quote(str(pack_id), safe=""),
        ),
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> BatteryPackTextFile:
    if response.status_code == 200:
        response_200 = BatteryPackTextFile.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    pack_id: str,
    *,
    client: ArmadaClient,
    path: str,
) -> BatteryPackTextFile:
    """Read battery pack file

    Args:
        pack_id (str): Pack directory slug
        path (str): Relative path inside the pack

    """

    return client.call(
        _get_kwargs(
            pack_id=pack_id,
            path=path,
        ),
        _parse_response,
    )


async def asyncio(
    pack_id: str,
    *,
    client: ArmadaClient,
    path: str,
) -> BatteryPackTextFile:
    """Read battery pack file

    Args:
        pack_id (str): Pack directory slug
        path (str): Relative path inside the pack

    """

    return await client.call_async(
        _get_kwargs(
            pack_id=pack_id,
            path=path,
        ),
        _parse_response,
    )
