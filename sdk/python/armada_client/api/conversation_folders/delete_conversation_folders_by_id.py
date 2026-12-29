from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.conversation_folder_delete_result import ConversationFolderDeleteResult
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    keep_conversations: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["keepConversations"] = keep_conversations

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "delete",
        "url": "/api/v1/conversation-folders/{id}".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> ConversationFolderDeleteResult:
    if response.status_code == 200:
        response_200 = ConversationFolderDeleteResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    keep_conversations: str | Unset = UNSET,
) -> ConversationFolderDeleteResult:
    """Delete a conversation folder

     Deletes a folder with every folder below it and all conversations in them, pinned and archived ones
    included. Running turns are cancelled first; the work a conversation started is untouched. One
    request deletes at most 1000 conversations: send it again until Complete is true, or until it
    deletes nothing more. With keepConversations=true only this folder goes, and its conversations and
    subfolders move up one level (409 when the folder above would be too full).

    Args:
        id (str): Folder ID (cfl_ prefix)
        keep_conversations (str | Unset): true to delete only the folder and move what it holds up
            one level (default false)

    """

    return client.call(
        _get_kwargs(
            id=id,
            keep_conversations=keep_conversations,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    keep_conversations: str | Unset = UNSET,
) -> ConversationFolderDeleteResult:
    """Delete a conversation folder

     Deletes a folder with every folder below it and all conversations in them, pinned and archived ones
    included. Running turns are cancelled first; the work a conversation started is untouched. One
    request deletes at most 1000 conversations: send it again until Complete is true, or until it
    deletes nothing more. With keepConversations=true only this folder goes, and its conversations and
    subfolders move up one level (409 when the folder above would be too full).

    Args:
        id (str): Folder ID (cfl_ prefix)
        keep_conversations (str | Unset): true to delete only the folder and move what it holds up
            one level (default false)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            keep_conversations=keep_conversations,
        ),
        _parse_response,
    )
