from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.fleet import Fleet
from ...models.fleet_input import FleetInput


def _get_kwargs(
    *,
    body: FleetInput,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/fleets",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Fleet:
    if response.status_code == 201:
        response_201 = Fleet.from_dict(response.json())

        return response_201

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: FleetInput,
) -> Fleet:
    """Create a fleet

     Creates a new fleet and returns it with an assigned ID.

    Args:
        body (FleetInput):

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
    body: FleetInput,
) -> Fleet:
    """Create a fleet

     Creates a new fleet and returns it with an assigned ID.

    Args:
        body (FleetInput):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
