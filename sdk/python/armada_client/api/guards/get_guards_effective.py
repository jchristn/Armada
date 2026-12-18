from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.guards_in_force import GuardsInForce
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    guard: str | Unset = UNSET,
    employee_id: str | Unset = UNSET,
    lineage_id: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["guard"] = guard

    params["employeeId"] = employee_id

    params["lineageId"] = lineage_id

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/guards/effective",
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> GuardsInForce:
    if response.status_code == 200:
        response_200 = GuardsInForce.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    guard: str | Unset = UNSET,
    employee_id: str | Unset = UNSET,
    lineage_id: str | Unset = UNSET,
) -> GuardsInForce:
    """Explain the guards in force

     The limits that apply to an employee, a lineage or both, where each comes from (Server, Tenant,
    Subtree or Lineage, with the id), and how much of it is used. Used is null for a guard that counts
    one act or one minute. Without employeeId and lineageId it answers for the tenant, and for a run
    about itself.

    Args:
        guard (str | Unset): One guard by its name, or by the name of one of its limits
        employee_id (str | Unset): Employee ID (emp_ prefix) or name
        lineage_id (str | Unset): Lineage ID (lin_ prefix)

    """

    return client.call(
        _get_kwargs(
            guard=guard,
            employee_id=employee_id,
            lineage_id=lineage_id,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    guard: str | Unset = UNSET,
    employee_id: str | Unset = UNSET,
    lineage_id: str | Unset = UNSET,
) -> GuardsInForce:
    """Explain the guards in force

     The limits that apply to an employee, a lineage or both, where each comes from (Server, Tenant,
    Subtree or Lineage, with the id), and how much of it is used. Used is null for a guard that counts
    one act or one minute. Without employeeId and lineageId it answers for the tenant, and for a run
    about itself.

    Args:
        guard (str | Unset): One guard by its name, or by the name of one of its limits
        employee_id (str | Unset): Employee ID (emp_ prefix) or name
        lineage_id (str | Unset): Lineage ID (lin_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            guard=guard,
            employee_id=employee_id,
            lineage_id=lineage_id,
        ),
        _parse_response,
    )
