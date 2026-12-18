from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.inbox_item_detail import InboxItemDetail


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/inbox/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> InboxItemDetail:
    if response.status_code == 200:
        response_200 = InboxItemDetail.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> InboxItemDetail:
    """Read an inbox item

     What a person reads before answering: the options the item takes now, and for a proposal its
    arguments, diff, reason, approvers and, as StandingAllow, the authority that approve_and_allow would
    create with how often the same ask was approved and denied.

    Args:
        id (str): Item ID: the ID of the thing behind it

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
) -> InboxItemDetail:
    """Read an inbox item

     What a person reads before answering: the options the item takes now, and for a proposal its
    arguments, diff, reason, approvers and, as StandingAllow, the authority that approve_and_allow would
    create with how often the same ask was approved and denied.

    Args:
        id (str): Item ID: the ID of the thing behind it

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
