from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.memory import Memory
from ...models.memory_input import MemoryInput


def _get_kwargs(
    id: str,
    *,
    body: MemoryInput,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/memories/{id}".format(
            id=quote(str(id), safe=""),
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
    *,
    client: ArmadaClient,
    body: MemoryInput,
) -> Memory:
    """Update a memory

     Updates a memory's fields. Increments the memory's version.

    Args:
        id (str): Memory ID (mem_ prefix)
        body (MemoryInput):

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
    body: MemoryInput,
) -> Memory:
    """Update a memory

     Updates a memory's fields. Increments the memory's version.

    Args:
        id (str): Memory ID (mem_ prefix)
        body (MemoryInput):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
