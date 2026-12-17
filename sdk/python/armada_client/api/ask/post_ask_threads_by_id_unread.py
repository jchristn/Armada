from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.ask_thread import AskThread


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/ask/threads/{id}/unread".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> AskThread:
    if response.status_code == 200:
        response_200 = AskThread.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> AskThread:
    """Mark a thread unread

     Sets UnreadCount to 1 when it is 0 (a non-zero count is kept) and returns the thread.

    Args:
        id (str): Thread ID (ath_ prefix)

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
) -> AskThread:
    """Mark a thread unread

     Sets UnreadCount to 1 when it is 0 (a non-zero count is kept) and returns the thread.

    Args:
        id (str): Thread ID (ath_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
