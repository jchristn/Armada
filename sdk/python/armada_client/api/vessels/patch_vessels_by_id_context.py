from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.vessel import Vessel
from ...models.vessel_input import VesselInput


def _get_kwargs(
    id: str,
    *,
    body: VesselInput,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "patch",
        "url": "/api/v1/vessels/{id}/context".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Vessel:
    if response.status_code == 200:
        response_200 = Vessel.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: VesselInput,
) -> Vessel:
    """Update vessel context

     Updates only the ProjectContext and StyleGuide fields of a vessel.

    Args:
        id (str): Vessel ID (vsl_ prefix)
        body (VesselInput):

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
    body: VesselInput,
) -> Vessel:
    """Update vessel context

     Updates only the ProjectContext and StyleGuide fields of a vessel.

    Args:
        id (str): Vessel ID (vsl_ prefix)
        body (VesselInput):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
