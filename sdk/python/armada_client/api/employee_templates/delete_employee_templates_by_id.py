from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.employee_template import EmployeeTemplate


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "delete",
        "url": "/api/v1/employee-templates/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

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
) -> EmployeeTemplate:
    """Delete an employee template

     Removes a template of the tenant. A built-in one cannot be removed. Employees hired from it keep
    what they were given. Tenant admin.

    Args:
        id (str): Template ID (etp_ prefix) or name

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
) -> EmployeeTemplate:
    """Delete an employee template

     Removes a template of the tenant. A built-in one cannot be removed. Employees hired from it keep
    what they were given. Tenant admin.

    Args:
        id (str): Template ID (etp_ prefix) or name

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
