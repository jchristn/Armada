from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.wake import Wake


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/wakes/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> Wake:
    if response.status_code == 200:
        response_200 = Wake.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> Wake:
    """Get a wake

     Returns a wake: its order, source, due and start instants, the turn or voyage it started, and its
    outcome and summary once it ended.

    Args:
        id (str): Wake ID (wak_ prefix)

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
) -> Wake:
    """Get a wake

     Returns a wake: its order, source, due and start instants, the turn or voyage it started, and its
    outcome and summary once it ended.

    Args:
        id (str): Wake ID (wak_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
