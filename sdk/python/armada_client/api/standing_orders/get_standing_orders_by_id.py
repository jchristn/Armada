from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.standing_order_detail import StandingOrderDetail


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/standing-orders/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> StandingOrderDetail:
    if response.status_code == 200:
        response_200 = StandingOrderDetail.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> StandingOrderDetail:
    """Get a standing order

     Returns an order with its effective interval bounds, the wake that runs now if any, and its ten
    latest ended wakes, newest first.

    Args:
        id (str): Standing order ID (sor_ prefix)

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
) -> StandingOrderDetail:
    """Get a standing order

     Returns an order with its effective interval bounds, the wake that runs now if any, and its ten
    latest ended wakes, newest first.

    Args:
        id (str): Standing order ID (sor_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
