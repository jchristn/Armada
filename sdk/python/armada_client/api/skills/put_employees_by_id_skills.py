from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.employee_skills import EmployeeSkills
from ...models.employee_skills_request import EmployeeSkillsRequest


def _get_kwargs(
    id: str,
    *,
    body: EmployeeSkillsRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/employees/{id}/skills".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EmployeeSkills:
    if response.status_code == 200:
        response_200 = EmployeeSkills.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: EmployeeSkillsRequest,
) -> EmployeeSkills:
    """Set the skills of an employee

     Replaces the skills attached to an employee with the ones named (IDs or names, at most 64). An empty
    list takes them all off. A person who may edit the employee sets them, and so does the run of an
    employee above it.

    Args:
        id (str): Employee ID (emp_ prefix)
        body (EmployeeSkillsRequest):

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
    body: EmployeeSkillsRequest,
) -> EmployeeSkills:
    """Set the skills of an employee

     Replaces the skills attached to an employee with the ones named (IDs or names, at most 64). An empty
    list takes them all off. A person who may edit the employee sets them, and so does the run of an
    employee above it.

    Args:
        id (str): Employee ID (emp_ prefix)
        body (EmployeeSkillsRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
