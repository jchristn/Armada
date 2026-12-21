from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.employee_prompt_preview import EmployeePromptPreview


def _get_kwargs(
    id: str,
    employee: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/project-profiles/{id}/employee-preview/{employee}".format(
            id=quote(str(id), safe=""),
            employee=quote(str(employee), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> EmployeePromptPreview:
    if response.status_code == 200:
        response_200 = EmployeePromptPreview.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    employee: str,
    *,
    client: ArmadaClient,
) -> EmployeePromptPreview:
    """Preview an employee prompt for a project profile

     Returns the base and effective (override-applied) employee prompt so the dashboard can render a live
    diff.

    Args:
        id (str): Project profile ID (ppf_ prefix)
        employee (str): Employee name (e.g. Principal Architect, Software Engineer, QA Engineer)

    """

    return client.call(
        _get_kwargs(
            id=id,
            employee=employee,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    employee: str,
    *,
    client: ArmadaClient,
) -> EmployeePromptPreview:
    """Preview an employee prompt for a project profile

     Returns the base and effective (override-applied) employee prompt so the dashboard can render a live
    diff.

    Args:
        id (str): Project profile ID (ppf_ prefix)
        employee (str): Employee name (e.g. Principal Architect, Software Engineer, QA Engineer)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            employee=employee,
        ),
        _parse_response,
    )
