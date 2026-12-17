from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.memory import Memory
from ...models.memory_input import MemoryInput


def _get_kwargs(
    *,
    body: MemoryInput,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/memories",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Memory:
    if response.status_code == 201:
        response_201 = Memory.from_dict(response.json())

        return response_201

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: MemoryInput,
) -> Memory:
    """Create or upsert a memory

     Creates a memory, or updates it in place when a memory with the same key already exists in the
    caller's tenant.

    Args:
        body (MemoryInput):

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
    body: MemoryInput,
) -> Memory:
    """Create or upsert a memory

     Creates a memory, or updates it in place when a memory with the same key already exists in the
    caller's tenant.

    Args:
        body (MemoryInput):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
