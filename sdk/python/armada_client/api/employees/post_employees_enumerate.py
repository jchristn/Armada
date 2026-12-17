from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.employee_enumerate_request import EmployeeEnumerateRequest
from ...models.enumeration_result_of_employee import EnumerationResultOfEmployee
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: EmployeeEnumerateRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/employees/enumerate",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfEmployee:
    if response.status_code == 200:
        response_200 = EnumerationResultOfEmployee.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: EmployeeEnumerateRequest | Unset = UNSET,
) -> EnumerationResultOfEmployee:
    """Enumerate employees

     One page of the employees the caller may see, newest first. Filters: Status (Active, Frozen or
    Retired), ExcludeRetired, Duty, ParentEmployeeId (direct reports), Shared, HasOffice, IsBuiltIn and
    the created-time range. Query string values override the body.

    Args:
        body (EmployeeEnumerateRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: EmployeeEnumerateRequest | Unset = UNSET,
) -> EnumerationResultOfEmployee:
    """Enumerate employees

     One page of the employees the caller may see, newest first. Filters: Status (Active, Frozen or
    Retired), ExcludeRetired, Duty, ParentEmployeeId (direct reports), Shared, HasOffice, IsBuiltIn and
    the created-time range. Query string values override the body.

    Args:
        body (EmployeeEnumerateRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
