from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.employee import Employee
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    successor_id: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["successorId"] = successor_id

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "delete",
        "url": "/api/v1/employees/{id}".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> Employee:
    if response.status_code == 200:
        response_200 = Employee.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    successor_id: str | Unset = UNSET,
) -> Employee:
    """Retire an employee

     Retires the employee. The record, its revisions and its history stay, and its name stays taken. Its
    direct reports move to the successor, or to its manager when none is named, its open inbox items
    close as Cancelled and its authority is revoked. A built-in employee cannot be retired. POST
    /api/v1/employees/{id}/retire does the same with a reason, and its preview shows what it would do.

    Args:
        id (str): Employee ID (emp_ prefix)
        successor_id (str | Unset): Employee that takes over the direct reports

    """

    return client.call(
        _get_kwargs(
            id=id,
            successor_id=successor_id,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    successor_id: str | Unset = UNSET,
) -> Employee:
    """Retire an employee

     Retires the employee. The record, its revisions and its history stay, and its name stays taken. Its
    direct reports move to the successor, or to its manager when none is named, its open inbox items
    close as Cancelled and its authority is revoked. A built-in employee cannot be retired. POST
    /api/v1/employees/{id}/retire does the same with a reason, and its preview shows what it would do.

    Args:
        id (str): Employee ID (emp_ prefix)
        successor_id (str | Unset): Employee that takes over the direct reports

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            successor_id=successor_id,
        ),
        _parse_response,
    )
