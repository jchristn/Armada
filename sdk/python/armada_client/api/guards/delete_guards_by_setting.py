from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.guard_limit_in_force import GuardLimitInForce
from ...types import UNSET, Unset


def _get_kwargs(
    setting: str,
    *,
    employee_id: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["employeeId"] = employee_id

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "delete",
        "url": "/api/v1/guards/{setting}".format(
            setting=quote(str(setting), safe=""),
        ),
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> GuardLimitInForce:
    if response.status_code == 200:
        response_200 = GuardLimitInForce.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    setting: str,
    *,
    client: ArmadaClient,
    employee_id: str | Unset = UNSET,
) -> GuardLimitInForce:
    """Remove a guard's limit

     Removes a limit that a person set for the tenant, or with employeeId for an executive's team, so
    that the one above it applies again. Returns the limit in force now. The same people may remove it
    as may set it.

    Args:
        setting (str): Name of the limit, for example lineageWork
        employee_id (str | Unset): The executive whose team it was set for (none for the tenant)

    """

    return client.call(
        _get_kwargs(
            setting=setting,
            employee_id=employee_id,
        ),
        _parse_response,
    )


async def asyncio(
    setting: str,
    *,
    client: ArmadaClient,
    employee_id: str | Unset = UNSET,
) -> GuardLimitInForce:
    """Remove a guard's limit

     Removes a limit that a person set for the tenant, or with employeeId for an executive's team, so
    that the one above it applies again. Returns the limit in force now. The same people may remove it
    as may set it.

    Args:
        setting (str): Name of the limit, for example lineageWork
        employee_id (str | Unset): The executive whose team it was set for (none for the tenant)

    """

    return await client.call_async(
        _get_kwargs(
            setting=setting,
            employee_id=employee_id,
        ),
        _parse_response,
    )
