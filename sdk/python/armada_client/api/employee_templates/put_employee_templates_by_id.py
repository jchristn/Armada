from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.employee_template import EmployeeTemplate
from ...models.employee_template_request import EmployeeTemplateRequest


def _get_kwargs(
    id: str,
    *,
    body: EmployeeTemplateRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/employee-templates/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EmployeeTemplate:
    if response.status_code == 200:
        response_200 = EmployeeTemplate.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: EmployeeTemplateRequest,
) -> EmployeeTemplate:
    """Update an employee template

     Changes the fields sent; the others stay. A built-in template cannot change. Employees hired from it
    keep what they were given. Tenant admin.

    Args:
        id (str): Template ID (etp_ prefix) or name
        body (EmployeeTemplateRequest):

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
    body: EmployeeTemplateRequest,
) -> EmployeeTemplate:
    """Update an employee template

     Changes the fields sent; the others stay. A built-in template cannot change. Employees hired from it
    keep what they were given. Tenant admin.

    Args:
        id (str): Template ID (etp_ prefix) or name
        body (EmployeeTemplateRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
