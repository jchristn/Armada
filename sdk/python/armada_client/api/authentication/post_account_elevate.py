from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.elevate_request import ElevateRequest
from ...models.elevation_result import ElevationResult


def _get_kwargs(
    *,
    body: ElevateRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/account/elevate",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> ElevationResult:
    if response.status_code == 200:
        response_200 = ElevationResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: ElevateRequest,
) -> ElevationResult:
    """Elevate the session

     Proves that the person of a session is present, with their password or the elevation secret the
    client registered at sign-in. Send the returned value in the X-Armada-Elevation header of each act
    that needs it, and keep it in memory only. It ends access.elevationMinutes after its last use, at
    sign-out, and when the Admiral restarts.

    Args:
        body (ElevateRequest):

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
    body: ElevateRequest,
) -> ElevationResult:
    """Elevate the session

     Proves that the person of a session is present, with their password or the elevation secret the
    client registered at sign-in. Send the returned value in the X-Armada-Elevation header of each act
    that needs it, and keep it in memory only. It ends access.elevationMinutes after its last use, at
    sign-out, and when the Admiral restarts.

    Args:
        body (ElevateRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
