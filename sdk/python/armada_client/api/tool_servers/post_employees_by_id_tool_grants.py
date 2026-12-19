from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.employee_tool_grant import EmployeeToolGrant
from ...models.tool_grant_request import ToolGrantRequest


def _get_kwargs(
    id: str,
    *,
    body: ToolGrantRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/employees/{id}/tool-grants".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EmployeeToolGrant:
    if response.status_code == 201:
        response_201 = EmployeeToolGrant.from_dict(response.json())

        return response_201

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: ToolGrantRequest,
) -> EmployeeToolGrant:
    """Grant a tool server

     Tenant admins. Gives a tool server to an employee under UseToolServer; its runs get the server from
    then on, where the host and harness allow and a shadow run only when it is ReadOnly. Granting it
    again changes nothing. An employee's call becomes a proposal.

    Args:
        id (str): Employee ID (emp_ prefix) or name
        body (ToolGrantRequest):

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
    body: ToolGrantRequest,
) -> EmployeeToolGrant:
    """Grant a tool server

     Tenant admins. Gives a tool server to an employee under UseToolServer; its runs get the server from
    then on, where the host and harness allow and a shadow run only when it is ReadOnly. Granting it
    again changes nothing. An employee's call becomes a proposal.

    Args:
        id (str): Employee ID (emp_ prefix) or name
        body (ToolGrantRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
