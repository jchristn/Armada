from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.fleet import Fleet
from ...models.fleet_input import FleetInput


def _get_kwargs(
    id: str,
    *,
    body: FleetInput,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/fleets/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Fleet:
    if response.status_code == 200:
        response_200 = Fleet.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: FleetInput,
) -> Fleet:
    """Update a fleet

     Updates an existing fleet by ID.

    Args:
        id (str): Fleet ID (flt_ prefix)
        body (FleetInput):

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
    body: FleetInput,
) -> Fleet:
    """Update a fleet

     Updates an existing fleet by ID.

    Args:
        id (str): Fleet ID (flt_ prefix)
        body (FleetInput):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
