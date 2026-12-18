from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError


def _get_kwargs(
    id: str,
    memory_id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "delete",
        "url": "/api/v1/employees/{id}/memory/{memory_id}".format(
            id=quote(str(id), safe=""),
            memory_id=quote(str(memory_id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> None:
    if response.status_code == 204:
        return None

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    memory_id: str,
    *,
    client: ArmadaClient,
) -> None:
    """Delete a note

     Deletes one note of the employee.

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
) -> None:
    """Delete a note

     Deletes one note of the employee.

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
