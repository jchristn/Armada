from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.employee_duties import EmployeeDuties


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/employees/{id}/duties".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> EmployeeDuties:
    if response.status_code == 200:
        response_200 = EmployeeDuties.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> EmployeeDuties:
    """Get an employee's duties

     Returns each duty with what Armada expects of a stage that carries it: what it submits, the sections
    of its result, and the Armada tools it may call. Change the duties with PUT on the employee.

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
) -> EmployeeDuties:
    """Get an employee's duties

     Returns each duty with what Armada expects of a stage that carries it: what it submits, the sections
    of its result, and the Armada tools it may call. Change the duties with PUT on the employee.

    Args:
        id (str): Employee ID (emp_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
