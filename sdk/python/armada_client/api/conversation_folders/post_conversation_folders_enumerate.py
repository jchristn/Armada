from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.conversation_folder_enumerate_request import ConversationFolderEnumerateRequest
from ...models.enumeration_result_of_conversation_folder import EnumerationResultOfConversationFolder
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: ConversationFolderEnumerateRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/conversation-folders/enumerate",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfConversationFolder:
    if response.status_code == 200:
        response_200 = EnumerationResultOfConversationFolder.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: ConversationFolderEnumerateRequest | Unset = UNSET,
) -> EnumerationResultOfConversationFolder:
    """Enumerate conversation folders

     Returns the caller's folders in tree order: each folder is followed by everything below it.
    EmployeeId keeps those of one executive. A folder tells its level (Depth), the conversations
    directly in it (ConversationCount) and totals of its whole branch. A folder is seen only by the
    person who made it.

    Args:
        body (ConversationFolderEnumerateRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: ConversationFolderEnumerateRequest | Unset = UNSET,
) -> EnumerationResultOfConversationFolder:
    """Enumerate conversation folders

     Returns the caller's folders in tree order: each folder is followed by everything below it.
    EmployeeId keeps those of one executive. A folder tells its level (Depth), the conversations
    directly in it (ConversationCount) and totals of its whole branch. A folder is seen only by the
    person who made it.

    Args:
        body (ConversationFolderEnumerateRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
