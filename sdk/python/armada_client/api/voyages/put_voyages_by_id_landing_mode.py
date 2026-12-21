from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.landing_mode_change_request import LandingModeChangeRequest
from ...models.landing_mode_change_request_input import LandingModeChangeRequestInput


def _get_kwargs(
    id: str,
    *,
    body: LandingModeChangeRequestInput,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/voyages/{id}/landing-mode".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> LandingModeChangeRequest:
    if response.status_code == 200:
        response_200 = LandingModeChangeRequest.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: LandingModeChangeRequestInput,
) -> LandingModeChangeRequest:
    """Set voyage landing mode

     Changes only the voyage landing mode. LandingMode is required; null inherits. Does not land finished
    work or release held landings. Use the existing mission Land action afterwards. LocalMerge requires
    a working directory and local path on the affected vessels.

    Args:
        id (str): Voyage ID
        body (LandingModeChangeRequestInput):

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
    body: LandingModeChangeRequestInput,
) -> LandingModeChangeRequest:
    """Set voyage landing mode

     Changes only the voyage landing mode. LandingMode is required; null inherits. Does not land finished
    work or release held landings. Use the existing mission Land action afterwards. LocalMerge requires
    a working directory and local path on the affected vessels.

    Args:
        id (str): Voyage ID
        body (LandingModeChangeRequestInput):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
