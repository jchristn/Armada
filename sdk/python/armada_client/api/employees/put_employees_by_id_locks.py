from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.employee_lock_request import EmployeeLockRequest
from ...models.employee_locks import EmployeeLocks
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: EmployeeLockRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/employees/{id}/locks".format(
            id=quote(str(id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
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
    body: EmployeeLockRequest | Unset = UNSET,
) -> EmployeeLocks:
    """Lock an employee against retuning

     Locks the whole definition, or the fields named, against retuning. A retune that touches a locked
    field is refused with Locked. A signed-in person's act (PersonOnly).

    Args:
        id (str): Employee id (emp_) or trial id (trl_), as the path says
        body (EmployeeLockRequest | Unset):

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
    body: EmployeeLockRequest | Unset = UNSET,
) -> EmployeeLocks:
    """Lock an employee against retuning

     Locks the whole definition, or the fields named, against retuning. A retune that touches a locked
    field is refused with Locked. A signed-in person's act (PersonOnly).

    Args:
        id (str): Employee id (emp_) or trial id (trl_), as the path says
        body (EmployeeLockRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
