from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.standing_order import StandingOrder
from ...models.standing_order_request import StandingOrderRequest


def _get_kwargs(
    id: str,
    *,
    body: StandingOrderRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/standing-orders/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> StandingOrder:
    if response.status_code == 200:
        response_200 = StandingOrder.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: StandingOrderRequest,
) -> StandingOrder:
    """Update a standing order

     Changes the fields given and keeps the rest; every change is a revision with its origin. A change of
    schedule starts the interval again at its minimum. The employee and the state do not change here:
    use pause and resume. The person who requested the order, the owner of its employee or a tenant
    admin may change it; an employee its own and its team's.

    Args:
        id (str): Standing order ID (sor_ prefix)
        body (StandingOrderRequest):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: StandingOrderRequest,
) -> StandingOrder:
    """Update a standing order

     Changes the fields given and keeps the rest; every change is a revision with its origin. A change of
    schedule starts the interval again at its minimum. The employee and the state do not change here:
    use pause and resume. The person who requested the order, the owner of its employee or a tenant
    admin may change it; an employee its own and its team's.

    Args:
        id (str): Standing order ID (sor_ prefix)
        body (StandingOrderRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
