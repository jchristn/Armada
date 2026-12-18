from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.freeze_detail import FreezeDetail


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/freezes/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> FreezeDetail:
    if response.status_code == 200:
        response_200 = FreezeDetail.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> FreezeDetail:
    """Get a freeze

     Returns a freeze with the work it holds, at most 100 of each kind.

    Args:
        id (str): Freeze ID (frz_ prefix)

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
) -> FreezeDetail:
    """Get a freeze

     Returns a freeze with the work it holds, at most 100 of each kind.

    Args:
        id (str): Freeze ID (frz_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
