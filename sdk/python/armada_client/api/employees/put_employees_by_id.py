from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.employee import Employee
from ...models.employee_update_request import EmployeeUpdateRequest


def _get_kwargs(
    id: str,
    *,
    body: EmployeeUpdateRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/employees/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Employee:
    if response.status_code == 200:
        response_200 = Employee.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: EmployeeUpdateRequest,
) -> Employee:
    """Update an employee

     Changes the fields the body carries and keeps the rest. Null or an empty string clears
    ParentEmployeeId (the employee becomes a root) and DefaultCaptainId; null clears SelectionStrategy,
    FirstResponseTimeoutMs, StageBudgetMinutes, OverrunAction and TurnSettings; an empty string clears
    Title and Description; an empty list clears CaptainPriorities and Ladder. A change to the definition
    writes a revision, with Reason and Evidence. A change to the name, title, scope or place in the tree
    does not. Only a signed-in person may send OwnerUserId, or move an executive.

    Args:
        id (str): Employee ID (emp_ prefix)
        body (EmployeeUpdateRequest):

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
    body: EmployeeUpdateRequest,
) -> Employee:
    """Update an employee

     Changes the fields the body carries and keeps the rest. Null or an empty string clears
    ParentEmployeeId (the employee becomes a root) and DefaultCaptainId; null clears SelectionStrategy,
    FirstResponseTimeoutMs, StageBudgetMinutes, OverrunAction and TurnSettings; an empty string clears
    Title and Description; an empty list clears CaptainPriorities and Ladder. A change to the definition
    writes a revision, with Reason and Evidence. A change to the name, title, scope or place in the tree
    does not. Only a signed-in person may send OwnerUserId, or move an executive.

    Args:
        id (str): Employee ID (emp_ prefix)
        body (EmployeeUpdateRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
