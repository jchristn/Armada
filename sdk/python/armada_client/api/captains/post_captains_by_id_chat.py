from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.captain_chat_request import CaptainChatRequest
from ...models.captain_chat_response import CaptainChatResponse
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: CaptainChatRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/captains/{id}/chat".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> CaptainChatResponse | IdempotentReplayNotice:
    if response.status_code == 200:
        response_200 = CaptainChatResponse.from_dict(response.json())

        return response_200

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: CaptainChatRequest,
    idempotency_key: str | Unset = UNSET,
) -> CaptainChatResponse | IdempotentReplayNotice:
    """Chat with a captain

     Send a chat turn directly to a captain's configured model (Mux/Ollama endpoints) and return the
    reply plus per-turn timing and token metrics.

    Args:
        id (str): Captain ID (cpt_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (CaptainChatRequest):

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
    body: CaptainChatRequest,
    idempotency_key: str | Unset = UNSET,
) -> CaptainChatResponse | IdempotentReplayNotice:
    """Chat with a captain

     Send a chat turn directly to a captain's configured model (Mux/Ollama endpoints) and return the
    reply plus per-turn timing and token metrics.

    Args:
        id (str): Captain ID (cpt_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (CaptainChatRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
