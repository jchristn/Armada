from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.conversation_message_send_request import ConversationMessageSendRequest
from ...models.conversation_message_send_response import ConversationMessageSendResponse
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: ConversationMessageSendRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/conversations/{id}/messages".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> ConversationMessageSendResponse | IdempotentReplayNotice:
    if response.status_code == 202:
        response_202 = ConversationMessageSendResponse.from_dict(response.json())

        return response_202

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: ConversationMessageSendRequest,
    idempotency_key: str | Unset = UNSET,
) -> ConversationMessageSendResponse | IdempotentReplayNotice:
    """Send a message

     Persists the user message and starts a turn that answers it in the background (202). While a turn
    runs the message waits: turnId is null, queuePosition is its place, and the next turn answers
    everything that waits. The detail of the conversation lists the waiting messages in queue, and
    employee.inbox.changed reports each change with the reason a turn cannot start. Streaming arrives as
    conversation.* and turn.changed WebSocket events. 403 when the caller is no longer a member of the
    office. 409 when the executive is retired or 50 messages wait already.

    Args:
        id (str): Conversation ID (ath_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (ConversationMessageSendRequest):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: ConversationMessageSendRequest,
    idempotency_key: str | Unset = UNSET,
) -> ConversationMessageSendResponse | IdempotentReplayNotice:
    """Send a message

     Persists the user message and starts a turn that answers it in the background (202). While a turn
    runs the message waits: turnId is null, queuePosition is its place, and the next turn answers
    everything that waits. The detail of the conversation lists the waiting messages in queue, and
    employee.inbox.changed reports each change with the reason a turn cannot start. Streaming arrives as
    conversation.* and turn.changed WebSocket events. 403 when the caller is no longer a member of the
    office. 409 when the executive is retired or 50 messages wait already.

    Args:
        id (str): Conversation ID (ath_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (ConversationMessageSendRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
