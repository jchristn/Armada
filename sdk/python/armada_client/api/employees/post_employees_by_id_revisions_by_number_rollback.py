from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.employee import Employee
from ...models.employee_change_note import EmployeeChangeNote
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    number: str,
    *,
    body: EmployeeChangeNote | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/employees/{id}/revisions/{number}/rollback".format(
            id=quote(str(id), safe=""),
            number=quote(str(number), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Employee:
    if response.status_code == 200:
        response_200 = Employee.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    number: str,
    *,
    client: ArmadaClient,
    body: EmployeeChangeNote | Unset = UNSET,
) -> Employee:
    """Roll an employee back

     Makes the definition of an earlier revision the active one again, as a new revision. The name,
    title, scope and place in the tree stay as they are. 400 when that definition is in use already.

    Args:
        id (str): Employee ID (emp_ prefix)
        number (str): Revision number
        body (EmployeeChangeNote | Unset):

    """

    return client.call(
        _get_kwargs(
            id=id,
            number=number,
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    number: str,
    *,
    client: ArmadaClient,
    body: EmployeeChangeNote | Unset = UNSET,
) -> Employee:
    """Roll an employee back

     Makes the definition of an earlier revision the active one again, as a new revision. The name,
    title, scope and place in the tree stay as they are. 400 when that definition is in use already.

    Args:
        id (str): Employee ID (emp_ prefix)
        number (str): Revision number
        body (EmployeeChangeNote | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            number=number,
            body=body,
        ),
        _parse_response,
    )
