from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.employee import Employee
from ...models.employee_create_request import EmployeeCreateRequest


def _get_kwargs(
    *,
    body: EmployeeCreateRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/employees",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Employee:
    if response.status_code == 201:
        response_201 = Employee.from_dict(response.json())

        return response_201

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: EmployeeCreateRequest,
) -> Employee:
    """Create an employee

     Creates an employee in the caller's tenant, with revision 1. Name is required. ParentEmployeeId is
    its manager; without one it is a root that answers to OwnerUserId, by default the caller. With no
    Duties it gets General, and with no PromptTemplateName the template of its first duty. A caller who
    is no admin creates a user-specific employee. Reason and Evidence are kept on the revision.

    Args:
        body (EmployeeCreateRequest):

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
    body: EmployeeCreateRequest,
) -> Employee:
    """Create an employee

     Creates an employee in the caller's tenant, with revision 1. Name is required. ParentEmployeeId is
    its manager; without one it is a root that answers to OwnerUserId, by default the caller. With no
    Duties it gets General, and with no PromptTemplateName the template of its first duty. A caller who
    is no admin creates a user-specific employee. Reason and Evidence are kept on the revision.

    Args:
        body (EmployeeCreateRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
