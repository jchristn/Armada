from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.message_thread_detail import MessageThreadDetail


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/message-threads/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> MessageThreadDetail:
    if response.status_code == 200:
        response_200 = MessageThreadDetail.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> MessageThreadDetail:
    """Get a message thread

     Returns a thread with its messages, oldest first, the latest 200 when there are more.

    Args:
        id (str): Thread ID (mth_ prefix)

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
) -> MessageThreadDetail:
    """Get a message thread

     Returns a thread with its messages, oldest first, the latest 200 when there are more.

    Args:
        id (str): Thread ID (mth_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
