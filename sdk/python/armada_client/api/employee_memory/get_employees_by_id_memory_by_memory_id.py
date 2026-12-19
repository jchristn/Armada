from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.memory import Memory


def _get_kwargs(
    id: str,
    memory_id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/employees/{id}/memory/{memory_id}".format(
            id=quote(str(id), safe=""),
            memory_id=quote(str(memory_id), safe=""),
        ),
    }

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
) -> Memory:
    """Get a note

     Returns one note of the employee, with who wrote it, in which lineage, for which member and whether
    it came from untrusted content.

    Args:
        id (str): Employee ID (emp_ prefix)
        memory_id (str): Note ID (mem_ prefix)

    """

    return client.call(
        _get_kwargs(
            id=id,
            memory_id=memory_id,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    memory_id: str,
    *,
    client: ArmadaClient,
) -> Memory:
    """Get a note

     Returns one note of the employee, with who wrote it, in which lineage, for which member and whether
    it came from untrusted content.

    Args:
        id (str): Employee ID (emp_ prefix)
        memory_id (str): Note ID (mem_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            memory_id=memory_id,
        ),
        _parse_response,
    )
