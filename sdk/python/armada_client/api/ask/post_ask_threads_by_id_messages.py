from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.ask_message_send_request import AskMessageSendRequest
from ...models.ask_message_send_response import AskMessageSendResponse


def _get_kwargs(
    id: str,
    *,
    body: AskMessageSendRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/ask/threads/{id}/messages".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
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
    body: AskMessageSendRequest,
) -> AskMessageSendResponse:
    """Send a message

     Persists the user message and runs the thread's captain turn in the background (202). Streaming
    arrives as ask.* WebSocket events. 409 when a turn is already running.

    Args:
        id (str): Thread ID (ath_ prefix)
        body (AskMessageSendRequest):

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
    body: AskMessageSendRequest,
) -> AskMessageSendResponse:
    """Send a message

     Persists the user message and runs the thread's captain turn in the background (202). Streaming
    arrives as ask.* WebSocket events. 409 when a turn is already running.

    Args:
        id (str): Thread ID (ath_ prefix)
        body (AskMessageSendRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
