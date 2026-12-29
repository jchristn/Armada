from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.conversation_folder import ConversationFolder
from ...models.conversation_folder_create_request import ConversationFolderCreateRequest
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: ConversationFolderCreateRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/conversation-folders",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> ConversationFolder | IdempotentReplayNotice:
    if response.status_code == 201:
        response_201 = ConversationFolder.from_dict(response.json())

        return response_201

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: ConversationFolderCreateRequest,
    idempotency_key: str | Unset = UNSET,
) -> ConversationFolder | IdempotentReplayNotice:
    """Create a conversation folder

     Creates a folder for the caller's conversations with one executive, at the top of its parent. Name
    is trimmed, 1 to 100 characters, and may repeat. EmployeeId is the executive of the parent, or the
    built-in one, when absent. Folders nest at most 5 levels deep, and one executive has at most 200
    (409).

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (ConversationFolderCreateRequest):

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
    body: ConversationFolderCreateRequest,
    idempotency_key: str | Unset = UNSET,
) -> ConversationFolder | IdempotentReplayNotice:
    """Create a conversation folder

     Creates a folder for the caller's conversations with one executive, at the top of its parent. Name
    is trimmed, 1 to 100 characters, and may repeat. EmployeeId is the executive of the parent, or the
    built-in one, when absent. Folders nest at most 5 levels deep, and one executive has at most 200
    (409).

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (ConversationFolderCreateRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
