from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.conversation_action_request import ConversationActionRequest
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.proposal import Proposal
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: ConversationActionRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/conversations/{id}/actions".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | Proposal:
    if response.status_code == 200:
        response_200 = Proposal.from_dict(response.json())

        return response_200

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: ConversationActionRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | Proposal:
    """Run an action

     Runs an MCP tool (same names and argument shapes as MCP) as an already-approved QuickAction proposal
    and returns the executed proposal. A tool call that runs or stores a command on a host takes a fresh
    elevation first (403 ElevationRequired), and is refused through the remote-access Proxy or for a
    held account, before anything is recorded.

    Args:
        id (str): Conversation ID (ath_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (ConversationActionRequest):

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
    body: ConversationActionRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | Proposal:
    """Run an action

     Runs an MCP tool (same names and argument shapes as MCP) as an already-approved QuickAction proposal
    and returns the executed proposal. A tool call that runs or stores a command on a host takes a fresh
    elevation first (403 ElevationRequired), and is refused through the remote-access Proxy or for a
    held account, before anything is recorded.

    Args:
        id (str): Conversation ID (ath_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (ConversationActionRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
