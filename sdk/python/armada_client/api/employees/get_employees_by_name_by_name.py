from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.employee import Employee


def _get_kwargs(
    name: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/employees/by-name/{name}".format(
            name=quote(str(name), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> Employee:
    if response.status_code == 200:
        response_200 = Employee.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    name: str,
    *,
    client: ArmadaClient,
) -> Employee:
    """Get an employee by name

     Returns the employee of the caller's tenant with this name, retired ones included, because a name
    stays taken.

    Args:
        name (str): Employee name

    """

    return client.call(
        _get_kwargs(
            name=name,
        ),
        _parse_response,
    )


async def asyncio(
    name: str,
    *,
    client: ArmadaClient,
) -> Employee:
    """Get an employee by name

     Returns the employee of the caller's tenant with this name, retired ones included, because a name
    stays taken.

    Args:
        name (str): Employee name

    """

    return await client.call_async(
        _get_kwargs(
            name=name,
        ),
        _parse_response,
    )
