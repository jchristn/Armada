from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.employee_locks import EmployeeLocks
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    fields: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["fields"] = fields

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "delete",
        "url": "/api/v1/employees/{id}/locks".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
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
    fields: str | Unset = UNSET,
) -> EmployeeLocks:
    """Unlock an employee

     Removes the locks named in the fields query value (comma separated), or every lock. A signed-in
    person's act (PersonOnly).

    Args:
        id (str): Employee id (emp_) or trial id (trl_), as the path says
        fields (str | Unset): Fields to unlock, comma separated; all when absent

    """

    return client.call(
        _get_kwargs(
            id=id,
            fields=fields,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    fields: str | Unset = UNSET,
) -> EmployeeLocks:
    """Unlock an employee

     Removes the locks named in the fields query value (comma separated), or every lock. A signed-in
    person's act (PersonOnly).

    Args:
        id (str): Employee id (emp_) or trial id (trl_), as the path says
        fields (str | Unset): Fields to unlock, comma separated; all when absent

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            fields=fields,
        ),
        _parse_response,
    )
