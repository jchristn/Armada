from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.vessel import Vessel
from ...models.vessel_build_context_request import VesselBuildContextRequest


def _get_kwargs(
    id: str,
    *,
    body: VesselBuildContextRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/vessels/{id}/build-context".format(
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
    body: VesselBuildContextRequest,
) -> Vessel:
    """Build or refine the vessel Model Context

     Launches the chosen captain in a worktree of the vessel repository to analyze it and write a Model
    Context document. Refines the existing context when one is present. Runs synchronously and can take
    several minutes.

    Args:
        id (str): Vessel ID (vsl_ prefix)
        body (VesselBuildContextRequest):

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
    body: VesselBuildContextRequest,
) -> Vessel:
    """Build or refine the vessel Model Context

     Launches the chosen captain in a worktree of the vessel repository to analyze it and write a Model
    Context document. Refines the existing context when one is present. Runs synchronously and can take
    several minutes.

    Args:
        id (str): Vessel ID (vsl_ prefix)
        body (VesselBuildContextRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
