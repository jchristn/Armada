from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.conversation_folder import ConversationFolder
from ...models.conversation_folder_update_request import ConversationFolderUpdateRequest


def _get_kwargs(
    id: str,
    *,
    body: ConversationFolderUpdateRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/conversation-folders/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> ConversationFolder:
    if response.status_code == 200:
        response_200 = ConversationFolder.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: ConversationFolderUpdateRequest,
) -> ConversationFolder:
    """Update a conversation folder

     Renames, collapses or expands, and moves a folder. Absent or null fields are unchanged. An empty
    ParentFolderId moves it to the top level. BeforeFolderId puts it in front of a folder with the same
    parent, and an empty one last; a new parent without it means the top. A folder cannot move into
    itself or its own branch, or deeper than 5 levels (409).

    Args:
        id (str): Folder ID (cfl_ prefix)
        body (ConversationFolderUpdateRequest):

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
    body: ConversationFolderUpdateRequest,
) -> ConversationFolder:
    """Update a conversation folder

     Renames, collapses or expands, and moves a folder. Absent or null fields are unchanged. An empty
    ParentFolderId moves it to the top level. BeforeFolderId puts it in front of a folder with the same
    parent, and an empty one last; a new parent without it means the top. A folder cannot move into
    itself or its own branch, or deeper than 5 levels (409).

    Args:
        id (str): Folder ID (cfl_ prefix)
        body (ConversationFolderUpdateRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
