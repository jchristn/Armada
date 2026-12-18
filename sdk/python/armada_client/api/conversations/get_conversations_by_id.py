from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.conversation_detail import ConversationDetail


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/conversations/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> ConversationDetail:
    if response.status_code == 200:
        response_200 = ConversationDetail.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> ConversationDetail:
    """Read a conversation

     Returns the conversation with TrackedWorkCount, PendingProposalCount, PendingCliPermissionCount, and
    the running turn's progress (ActiveTurn, with ToolCallCount). The collections are paged: POST
    .../work/enumerate, .../proposals/enumerate, .../tool-calls/enumerate, and POST /api/v1/cli-
    permissions/requests/enumerate with conversationId.

    Args:
        id (str): Conversation ID (ath_ prefix)

    """

    return client.call(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
) -> ConversationDetail:
    """Read a conversation

     Returns the conversation with TrackedWorkCount, PendingProposalCount, PendingCliPermissionCount, and
    the running turn's progress (ActiveTurn, with ToolCallCount). The collections are paged: POST
    .../work/enumerate, .../proposals/enumerate, .../tool-calls/enumerate, and POST /api/v1/cli-
    permissions/requests/enumerate with conversationId.

    Args:
        id (str): Conversation ID (ath_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
