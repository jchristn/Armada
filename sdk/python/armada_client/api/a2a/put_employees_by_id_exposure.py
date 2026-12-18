from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.employee import Employee
from ...models.employee_exposure_request import EmployeeExposureRequest


def _get_kwargs(
    id: str,
    *,
    body: EmployeeExposureRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/employees/{id}/exposure".format(
            id=quote(str(id), safe=""),
        ),
    }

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
    *,
    client: ArmadaClient,
    body: EmployeeExposureRequest,
) -> Employee:
    """Set an employee's exposure

     Who outside the tree may reach the employee over A2A at /a2a/{tenant}/{handle}: None, Tenant (people
    and peers of the tenant, with a credential) or Public (the card without a credential; tasks still
    need one). The owner and the tenant's administrators change it. Raising it is a person's act: a
    token or an agent gets 403 with Data.Code PersonOnly. Lowering it is open to any of them.

    Args:
        id (str): Employee ID (emp_ prefix)
        body (EmployeeExposureRequest):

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
    body: EmployeeExposureRequest,
) -> Employee:
    """Set an employee's exposure

     Who outside the tree may reach the employee over A2A at /a2a/{tenant}/{handle}: None, Tenant (people
    and peers of the tenant, with a credential) or Public (the card without a credential; tasks still
    need one). The owner and the tenant's administrators change it. Raising it is a person's act: a
    token or an agent gets 403 with Data.Code PersonOnly. Lowering it is open to any of them.

    Args:
        id (str): Employee ID (emp_ prefix)
        body (EmployeeExposureRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
