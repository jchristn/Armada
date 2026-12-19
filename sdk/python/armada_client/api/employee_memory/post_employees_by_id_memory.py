from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.memory import Memory
from ...models.memory_note_request import MemoryNoteRequest
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: MemoryNoteRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/employees/{id}/memory".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | Memory:
    if response.status_code == 200:
        response_200 = Memory.from_dict(response.json())

        return response_200

    if response.status_code == 201:
        response_201 = Memory.from_dict(response.json())

        return response_201

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: MemoryNoteRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | Memory:
    """Write a note

     Writes a note into the employee's memory. memoryScope is Employee (default), Team (the employee must
    have direct reports) or Organization (the employee must be a root). A note with a key the employee
    already has in that scope replaces it; give expectedVersion to replace only the version you read.
    pinned puts it in the pinned set every prompt of the employees that read it carries, refused with
    MemoryPinLimit when the set is full. A run writes only its own notes, never from a private
    conversation (MemoryPrivateConversation), and never pins a note from untrusted content
    (MemoryNotAllowed).

    Args:
        id (str): Employee ID (emp_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (MemoryNoteRequest):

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
    body: MemoryNoteRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | Memory:
    """Write a note

     Writes a note into the employee's memory. memoryScope is Employee (default), Team (the employee must
    have direct reports) or Organization (the employee must be a root). A note with a key the employee
    already has in that scope replaces it; give expectedVersion to replace only the version you read.
    pinned puts it in the pinned set every prompt of the employees that read it carries, refused with
    MemoryPinLimit when the set is full. A run writes only its own notes, never from a private
    conversation (MemoryPrivateConversation), and never pins a note from untrusted content
    (MemoryNotAllowed).

    Args:
        id (str): Employee ID (emp_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (MemoryNoteRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
