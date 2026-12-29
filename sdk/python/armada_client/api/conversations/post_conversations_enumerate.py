from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.conversation_enumerate_request import ConversationEnumerateRequest
from ...models.enumeration_result_of_conversation import EnumerationResultOfConversation
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: ConversationEnumerateRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/conversations/enumerate",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfConversation:
    if response.status_code == 200:
        response_200 = EnumerationResultOfConversation.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: ConversationEnumerateRequest | Unset = UNSET,
) -> EnumerationResultOfConversation:
    """Enumerate conversations

     Returns the caller's conversations, pinned first, then by most recent activity. SharedWithMe returns
    the ones other people shared in the offices the caller owns or is a member of instead. EmployeeId,
    VesselId and ObjectiveId narrow the list. FolderId returns only the conversations directly in that
    folder, in the order of the folder; Unfiled returns only those outside folders; both together are
    400, and a folder of another user is 404. Archived conversations are excluded unless IncludeArchived
    is true.

    Args:
        body (ConversationEnumerateRequest | Unset):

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
    body: ConversationEnumerateRequest | Unset = UNSET,
) -> EnumerationResultOfConversation:
    """Enumerate conversations

     Returns the caller's conversations, pinned first, then by most recent activity. SharedWithMe returns
    the ones other people shared in the offices the caller owns or is a member of instead. EmployeeId,
    VesselId and ObjectiveId narrow the list. FolderId returns only the conversations directly in that
    folder, in the order of the folder; Unfiled returns only those outside folders; both together are
    400, and a folder of another user is 404. Archived conversations are excluded unless IncludeArchived
    is true.

    Args:
        body (ConversationEnumerateRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
