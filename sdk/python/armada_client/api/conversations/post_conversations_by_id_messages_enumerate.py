from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.conversation_message_enumerate_request import ConversationMessageEnumerateRequest
from ...models.conversation_message_page import ConversationMessagePage
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: ConversationMessageEnumerateRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/conversations/{id}/messages/enumerate".format(
            id=quote(str(id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> ConversationMessagePage:
    if response.status_code == 200:
        response_200 = ConversationMessagePage.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: ConversationMessageEnumerateRequest | Unset = UNSET,
) -> ConversationMessagePage:
    """Enumerate conversation messages

     Returns the newest page of messages (or the page before BeforeSequence; MaxResults 1 to 200, default
    50), oldest first within the page, each with ToolCallCount, Proposal, and TrackedWork (a counts-only
    snapshot). Tool calls are paged with POST .../tool-calls/enumerate.

    Args:
        id (str): Conversation ID (ath_ prefix)
        body (ConversationMessageEnumerateRequest | Unset):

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
    body: ConversationMessageEnumerateRequest | Unset = UNSET,
) -> ConversationMessagePage:
    """Enumerate conversation messages

     Returns the newest page of messages (or the page before BeforeSequence; MaxResults 1 to 200, default
    50), oldest first within the page, each with ToolCallCount, Proposal, and TrackedWork (a counts-only
    snapshot). Tool calls are paged with POST .../tool-calls/enumerate.

    Args:
        id (str): Conversation ID (ath_ prefix)
        body (ConversationMessageEnumerateRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
