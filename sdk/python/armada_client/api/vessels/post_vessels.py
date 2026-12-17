from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.vessel import Vessel
from ...models.vessel_input import VesselInput


def _get_kwargs(
    *,
    body: VesselInput,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/vessels",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Vessel:
    if response.status_code == 201:
        response_201 = Vessel.from_dict(response.json())

        return response_201

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: VesselInput,
) -> Vessel:
    """Create a vessel

     Registers a new vessel (git repository) and returns it with an assigned ID.

    Args:
        body (VesselInput):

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
    body: VesselInput,
) -> Vessel:
    """Create a vessel

     Registers a new vessel (git repository) and returns it with an assigned ID.

    Args:
        body (VesselInput):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
