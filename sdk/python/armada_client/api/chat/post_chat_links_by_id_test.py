from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.chat_post import ChatPost
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/chat/links/{id}/test".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> ChatPost | IdempotentReplayNotice:
    if response.status_code == 202:
        response_202 = ChatPost.from_dict(response.json())

        return response_202

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    idempotency_key: str | Unset = UNSET,
) -> ChatPost | IdempotentReplayNotice:
    """Test a chat link

     Posts a short test in the channel. Read the post with POST /api/v1/chat/posts/enumerate to see
    whether it arrived. A link for direct messages has no channel to post in. A tenant admin's act from
    a signed-in session.

    Args:
        id (str): Link ID (chl_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.

    """

    return client.call(
        _get_kwargs(
            id=id,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    idempotency_key: str | Unset = UNSET,
) -> ChatPost | IdempotentReplayNotice:
    """Test a chat link

     Posts a short test in the channel. Read the post with POST /api/v1/chat/posts/enumerate to see
    whether it arrived. A link for direct messages has no channel to post in. A tenant admin's act from
    a signed-in session.

    Args:
        id (str): Link ID (chl_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
