from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.guard_limit import GuardLimit
from ...models.guard_set_request import GuardSetRequest


def _get_kwargs(
    *,
    body: GuardSetRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/guards",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> GuardLimit:
    if response.status_code == 200:
        response_200 = GuardLimit.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: GuardSetRequest,
) -> GuardLimit:
    """Set a guard's limit

     Sets one limit by its name (the Setting of GET /api/v1/guards), or switches its guard on or off.
    Without EmployeeId it is for the tenant and takes a tenant admin. With EmployeeId it is for that
    executive's whole team, takes its owner, a member of its office who may approve or a tenant admin,
    and may only be stricter than what applies above it. Only a signed-in person changes a guard: every
    token and run is refused with PersonOnly.

    Args:
        body (GuardSetRequest):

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
    body: GuardSetRequest,
) -> GuardLimit:
    """Set a guard's limit

     Sets one limit by its name (the Setting of GET /api/v1/guards), or switches its guard on or off.
    Without EmployeeId it is for the tenant and takes a tenant admin. With EmployeeId it is for that
    executive's whole team, takes its owner, a member of its office who may approve or a tenant admin,
    and may only be stricter than what applies above it. Only a signed-in person changes a guard: every
    token and run is refused with PersonOnly.

    Args:
        body (GuardSetRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
