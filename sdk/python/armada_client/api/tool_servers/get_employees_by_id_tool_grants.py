from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.employee_tool_grants import EmployeeToolGrants


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/employees/{id}/tool-grants".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> EmployeeToolGrants:
    if response.status_code == 200:
        response_200 = EmployeeToolGrants.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> EmployeeToolGrants:
    """List an employee's tool servers

     The tool servers granted to an employee under UseToolServer, with each server's name and effect
    class.

    Args:
        id (str): Employee ID (emp_ prefix) or name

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
) -> EmployeeToolGrants:
    """List an employee's tool servers

     The tool servers granted to an employee under UseToolServer, with each server's name and effect
    class.

    Args:
        id (str): Employee ID (emp_ prefix) or name

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
