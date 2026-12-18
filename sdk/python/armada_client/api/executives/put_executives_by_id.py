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
        "url": "/api/v1/executives/{id}".format(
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
    """Update an executive

     Changes the fields the body carries, by the rules of PUT /api/v1/employees/{id}. Only a signed-in
    person may change OwnerUserId or ParentEmployeeId. OwnerUserId names the person it answers to; once
    it has one, only that person, the members of its office and the tenant admins may talk to it.

    Args:
        id (str): Executive ID (emp_ prefix)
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
    """Update an executive

     Changes the fields the body carries, by the rules of PUT /api/v1/employees/{id}. Only a signed-in
    person may change OwnerUserId or ParentEmployeeId. OwnerUserId names the person it answers to; once
    it has one, only that person, the members of its office and the tenant admins may talk to it.

    Args:
        id (str): Executive ID (emp_ prefix)
        body (EmployeeUpdateRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
