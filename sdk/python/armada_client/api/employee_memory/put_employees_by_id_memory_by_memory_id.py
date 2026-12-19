from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.memory import Memory
from ...models.memory_note_request import MemoryNoteRequest


def _get_kwargs(
    id: str,
    memory_id: str,
    *,
    body: MemoryNoteRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/employees/{id}/memory/{memory_id}".format(
            id=quote(str(id), safe=""),
            memory_id=quote(str(memory_id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Memory:
    if response.status_code == 200:
        response_200 = Memory.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    memory_id: str,
    *,
    client: ArmadaClient,
    body: MemoryNoteRequest,
) -> Memory:
    """Change a note

     Changes the fields given and leaves the others. expectedVersion is required: a note that changed
    after you read it is refused with MemoryVersionConflict and Data.CurrentVersion. Pinning follows the
    rules of writing a note; a manager above the owner may pin any of its notes.

    Args:
        id (str): Employee ID (emp_ prefix)
        memory_id (str): Note ID (mem_ prefix)
        body (MemoryNoteRequest):

    """

    return client.call(
        _get_kwargs(
            id=id,
            memory_id=memory_id,
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    memory_id: str,
    *,
    client: ArmadaClient,
    body: MemoryNoteRequest,
) -> Memory:
    """Change a note

     Changes the fields given and leaves the others. expectedVersion is required: a note that changed
    after you read it is refused with MemoryVersionConflict and Data.CurrentVersion. Pinning follows the
    rules of writing a note; a manager above the owner may pin any of its notes.

    Args:
        id (str): Employee ID (emp_ prefix)
        memory_id (str): Note ID (mem_ prefix)
        body (MemoryNoteRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            memory_id=memory_id,
            body=body,
        ),
        _parse_response,
    )
