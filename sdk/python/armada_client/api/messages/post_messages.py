from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.agent_message import AgentMessage
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.message_send_request import MessageSendRequest
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: MessageSendRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/messages",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> AgentMessage | IdempotentReplayNotice:
    if response.status_code == 201:
        response_201 = AgentMessage.from_dict(response.json())

        return response_201

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: MessageSendRequest,
    idempotency_key: str | Unset = UNSET,
) -> AgentMessage | IdempotentReplayNotice:
    """Send a message

     Sends a message to employees, or answers a thread. A person may message every employee they can see.
    It is filed in the inbox of each recipient, whose next turn reads it; Urgent wakes the recipient.
    Leave To out in an answer to reach everybody else in the thread. Refused with 409 and Data.Code
    Frozen while a freeze holds a recipient, ThreadClosed on a closed thread, and GuardTripped when the
    thread is full, which closes it. A run of an employee also needs a line to each recipient (NoLine)
    and is bounded by the hop limit and the send rate.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (MessageSendRequest):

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
    body: MessageSendRequest,
    idempotency_key: str | Unset = UNSET,
) -> AgentMessage | IdempotentReplayNotice:
    """Send a message

     Sends a message to employees, or answers a thread. A person may message every employee they can see.
    It is filed in the inbox of each recipient, whose next turn reads it; Urgent wakes the recipient.
    Leave To out in an answer to reach everybody else in the thread. Refused with 409 and Data.Code
    Frozen while a freeze holds a recipient, ThreadClosed on a closed thread, and GuardTripped when the
    thread is full, which closes it. A run of an employee also needs a line to each recipient (NoLine)
    and is bounded by the hop limit and the send rate.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (MessageSendRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
