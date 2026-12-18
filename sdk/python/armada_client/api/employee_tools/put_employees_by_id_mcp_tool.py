from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.employee_tool import EmployeeTool
from ...models.employee_tool_request import EmployeeToolRequest
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: EmployeeToolRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/employees/{id}/mcp-tool".format(
            id=quote(str(id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EmployeeTool:
    if response.status_code == 200:
        response_200 = EmployeeTool.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: EmployeeToolRequest | Unset = UNSET,
) -> EmployeeTool:
    """Offer an employee as an MCP tool

     Offers the employee on the Admiral's MCP server, to its owner's and admins' own sessions, as a tool
    that asks it a question. The name defaults to employee_ and its handle, and never begins armada_. A
    caller sees at most 20 such tools. Calling one creates the same task as any other question.

    Args:
        id (str): Employee ID (emp_ prefix) or name
        body (EmployeeToolRequest | Unset):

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
    body: EmployeeToolRequest | Unset = UNSET,
) -> EmployeeTool:
    """Offer an employee as an MCP tool

     Offers the employee on the Admiral's MCP server, to its owner's and admins' own sessions, as a tool
    that asks it a question. The name defaults to employee_ and its handle, and never begins armada_. A
    caller sees at most 20 such tools. Calling one creates the same task as any other question.

    Args:
        id (str): Employee ID (emp_ prefix) or name
        body (EmployeeToolRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
