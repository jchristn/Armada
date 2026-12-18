from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.employee_skills import EmployeeSkills


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/employees/{id}/skills".format(
            id=quote(str(id), safe=""),
        ),
    }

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
) -> EmployeeSkills:
    """Get the skills of an employee

     The skills attached to an employee, and the skills whose reach (Subtree or Employee) takes them to
    it. Both reach its prompt beside the project profile's skills, and its Agent Card.

    Args:
        id (str): Employee ID (emp_ prefix)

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
) -> EmployeeSkills:
    """Get the skills of an employee

     The skills attached to an employee, and the skills whose reach (Subtree or Employee) takes them to
    it. Both reach its prompt beside the project profile's skills, and its Agent Card.

    Args:
        id (str): Employee ID (emp_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
