from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.conversation import Conversation
from ...models.conversation_update_request import ConversationUpdateRequest


def _get_kwargs(
    id: str,
    *,
    body: ConversationUpdateRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/conversations/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Conversation:
    if response.status_code == 200:
        response_200 = Conversation.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: ConversationUpdateRequest,
) -> Conversation:
    """Update a conversation

     Updates title, sharing, vessel, objective, captain, auto-approve, pinned, archived, Harbor, working
    directory or command policy. Only the person who started the conversation may. Absent fields are
    unchanged; CaptainId null clears the captain, and CliPermissionPolicy null clears the policy, so
    that it is inherited. Bypass needs an admin (403). HarborId, WorkingDirectory, VesselId and
    ObjectiveId are unchanged when null or absent and cleared when empty; one that is unknown returns
    400.

    Args:
        id (str): Conversation ID (ath_ prefix)
        body (ConversationUpdateRequest):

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
    body: ConversationUpdateRequest,
) -> Conversation:
    """Update a conversation

     Updates title, sharing, vessel, objective, captain, auto-approve, pinned, archived, Harbor, working
    directory or command policy. Only the person who started the conversation may. Absent fields are
    unchanged; CaptainId null clears the captain, and CliPermissionPolicy null clears the policy, so
    that it is inherited. Bypass needs an admin (403). HarborId, WorkingDirectory, VesselId and
    ObjectiveId are unchanged when null or absent and cleared when empty; one that is unknown returns
    400.

    Args:
        id (str): Conversation ID (ath_ prefix)
        body (ConversationUpdateRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
