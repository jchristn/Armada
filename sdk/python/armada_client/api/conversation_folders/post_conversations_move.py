from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.conversation_move_request import ConversationMoveRequest
from ...models.conversation_move_result import ConversationMoveResult
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: ConversationMoveRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/conversations/move",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> ConversationMoveResult | IdempotentReplayNotice:
    if response.status_code == 200:
        response_200 = ConversationMoveResult.from_dict(response.json())

        return response_200

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: ConversationMoveRequest,
    idempotency_key: str | Unset = UNSET,
) -> ConversationMoveResult | IdempotentReplayNotice:
    """Move conversations

     Puts up to 1000 of the caller's conversations in a folder of the same executive, changes their order
    in it, or takes them out. FolderId must be present; null or empty takes them out. They go to the top
    in the order given, in front of BeforeConversationId, or last when that is empty. All of them move,
    or none.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (ConversationMoveRequest):

    """

    return client.call(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: ConversationMoveRequest,
    idempotency_key: str | Unset = UNSET,
) -> ConversationMoveResult | IdempotentReplayNotice:
    """Move conversations

     Puts up to 1000 of the caller's conversations in a folder of the same executive, changes their order
    in it, or takes them out. FolderId must be present; null or empty takes them out. They go to the top
    in the order given, in front of BeforeConversationId, or last when that is empty. All of them move,
    or none.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (ConversationMoveRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
