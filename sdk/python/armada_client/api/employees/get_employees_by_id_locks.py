from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.employee_locks import EmployeeLocks


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/employees/{id}/locks".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> EmployeeLocks:
    if response.status_code == 200:
        response_200 = EmployeeLocks.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> EmployeeLocks:
    """Get the locks of an employee

     The fields of the employee's definition a person locked against retuning, and the fields a lock may
    name.

    Args:
        id (str): Employee id (emp_) or trial id (trl_), as the path says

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
) -> EmployeeLocks:
    """Get the locks of an employee

     The fields of the employee's definition a person locked against retuning, and the fields a lock may
    name.

    Args:
        id (str): Employee id (emp_) or trial id (trl_), as the path says

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
