from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.success_result import SuccessResult


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/chat/connections/{id}/teams".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> SuccessResult:
    if response.status_code == 200:
        response_200 = SuccessResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> SuccessResult:
    """Deliver to a Teams connection

     The messaging endpoint of a Teams bot, which only Microsoft calls. No Armada credential: the token
    of the call must be signed by a key that Microsoft publishes and endorses for Teams, for this bot
    and this service address, and the activity must be of the connection's tenant. A repeat stores
    nothing new. At most 256 KiB.

    Args:
        id (str): Connection ID (chc_ prefix)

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
) -> SuccessResult:
    """Deliver to a Teams connection

     The messaging endpoint of a Teams bot, which only Microsoft calls. No Armada credential: the token
    of the call must be signed by a key that Microsoft publishes and endorses for Teams, for this bot
    and this service address, and the activity must be of the connection's tenant. A repeat stores
    nothing new. At most 256 KiB.

    Args:
        id (str): Connection ID (chc_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
