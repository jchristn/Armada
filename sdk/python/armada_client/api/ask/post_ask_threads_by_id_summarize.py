from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.ask_message_send_response import AskMessageSendResponse


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/ask/threads/{id}/summarize".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> AskMessageSendResponse:
    if response.status_code == 202:
        response_202 = AskMessageSendResponse.from_dict(response.json())

        return response_202

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> AskMessageSendResponse:
    """Summarize a thread

     Writes a summary in the background (202): by the captain when the thread has one, otherwise
    deterministically. Posts a Summary message and sets SummaryText.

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
) -> AskMessageSendResponse:
    """Summarize a thread

     Writes a summary in the background (202): by the captain when the thread has one, otherwise
    deterministically. Posts a Summary message and sets SummaryText.

    Args:
        id (str): Thread ID (ath_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
