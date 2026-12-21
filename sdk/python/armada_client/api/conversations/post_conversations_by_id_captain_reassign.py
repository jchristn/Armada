from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.conversation import Conversation
from ...models.conversation_captain_reassign_request import ConversationCaptainReassignRequest
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: ConversationCaptainReassignRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/conversations/{id}/captain-reassign".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Conversation | IdempotentReplayNotice:
    if response.status_code == 200:
        response_200 = Conversation.from_dict(response.json())

        return response_200

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: ConversationCaptainReassignRequest,
    idempotency_key: str | Unset = UNSET,
) -> Conversation | IdempotentReplayNotice:
    """Move a waiting reply to another captain

     Moves the reply that has not started, because its captain is busy or unavailable, to another
    captain, and tries to start it at once. The message, the turn and its place in the queue stay. The
    conversation gets the same captain, so the messages behind it and later ones follow. CaptainId is
    required; null means any free captain that the executive's routing allows. A busy captain may be
    named, and the reply then waits for it. Only the person who started the conversation may (404 for
    anybody else). 400 for a captain that is unknown, inactive or cannot hold approvals. 409 when no
    reply waits, because it already started or ended; nothing is changed then.

    Args:
        id (str): Conversation ID (ath_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (ConversationCaptainReassignRequest):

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
    body: ConversationCaptainReassignRequest,
    idempotency_key: str | Unset = UNSET,
) -> Conversation | IdempotentReplayNotice:
    """Move a waiting reply to another captain

     Moves the reply that has not started, because its captain is busy or unavailable, to another
    captain, and tries to start it at once. The message, the turn and its place in the queue stay. The
    conversation gets the same captain, so the messages behind it and later ones follow. CaptainId is
    required; null means any free captain that the executive's routing allows. A busy captain may be
    named, and the reply then waits for it. Only the person who started the conversation may (404 for
    anybody else). 400 for a captain that is unknown, inactive or cannot hold approvals. 409 when no
    reply waits, because it already started or ended; nothing is changed then.

    Args:
        id (str): Conversation ID (ath_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (ConversationCaptainReassignRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
