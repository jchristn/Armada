from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.standing_order import StandingOrder
from ...models.standing_order_act_request import StandingOrderActRequest
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: StandingOrderActRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/standing-orders/{id}/resume".format(
            id=quote(str(id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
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
    body: StandingOrderActRequest | Unset = UNSET,
) -> StandingOrder:
    """Resume a standing order

     Activates a Draft or resumes a Paused order, and answers the hold of an order an Attention or
    Escalated wake held. Its failure count clears and its interval starts again at the minimum.

    Args:
        id (str): Standing order ID (sor_ prefix)
        body (StandingOrderActRequest | Unset):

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
    body: StandingOrderActRequest | Unset = UNSET,
) -> StandingOrder:
    """Resume a standing order

     Activates a Draft or resumes a Paused order, and answers the hold of an order an Attention or
    Escalated wake held. Its failure count clears and its interval starts again at the minimum.

    Args:
        id (str): Standing order ID (sor_ prefix)
        body (StandingOrderActRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
