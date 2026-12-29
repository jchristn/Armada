from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.conversation import Conversation
from ...models.conversation_create_request import ConversationCreateRequest
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: ConversationCreateRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/conversations",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Conversation | IdempotentReplayNotice:
    if response.status_code == 201:
        response_201 = Conversation.from_dict(response.json())

        return response_201

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: ConversationCreateRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> Conversation | IdempotentReplayNotice:
    """Create a conversation

     Creates a conversation with an executive: EmployeeId, or the built-in executive without one. Only
    the caller reads it unless Shared is true, which lets the owner and the members of the office read
    it and write in it too. VesselId and ObjectiveId say what it is about. FolderId starts it at the top
    of one of the caller's folders, with the executive of the folder. The title defaults to "New
    conversation" and is replaced by the first message. HarborId (a Harbor in the caller's tenant) runs
    every turn on that Harbor's machine; WorkingDirectory (at most 1024 characters, a leading ~ is that
    machine's home directory) is the folder the captain runs in. Returns 400 for an unknown executive,
    folder, vessel, objective, captain or Harbor, a folder of another executive, or a directory that is
    too long, and 409 for a full folder.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (ConversationCreateRequest | Unset):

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
    body: ConversationCreateRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> Conversation | IdempotentReplayNotice:
    """Create a conversation

     Creates a conversation with an executive: EmployeeId, or the built-in executive without one. Only
    the caller reads it unless Shared is true, which lets the owner and the members of the office read
    it and write in it too. VesselId and ObjectiveId say what it is about. FolderId starts it at the top
    of one of the caller's folders, with the executive of the folder. The title defaults to "New
    conversation" and is replaced by the first message. HarborId (a Harbor in the caller's tenant) runs
    every turn on that Harbor's machine; WorkingDirectory (at most 1024 characters, a leading ~ is that
    machine's home directory) is the folder the captain runs in. Returns 400 for an unknown executive,
    folder, vessel, objective, captain or Harbor, a folder of another executive, or a directory that is
    too long, and 409 for a full folder.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (ConversationCreateRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
