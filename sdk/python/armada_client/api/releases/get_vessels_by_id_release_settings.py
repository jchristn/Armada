from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.vessel_release_settings import VesselReleaseSettings


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/vessels/{id}/release-settings".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> VesselReleaseSettings:
    if response.status_code == 200:
        response_200 = VesselReleaseSettings.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> VesselReleaseSettings:
    """Get how a vessel is released

     The files that hold the version with the pattern for each, the tag pattern, the changelog, the smoke
    command, and whether a version change outside a release is stopped. Locations that nobody set are
    detected.

    Args:
        id (str): Vessel ID (vsl_ prefix)

    """

    return client.call(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
) -> VesselReleaseSettings:
    """Get how a vessel is released

     The files that hold the version with the pattern for each, the tag pattern, the changelog, the smoke
    command, and whether a version change outside a release is stopped. Locations that nobody set are
    detected.

    Args:
        id (str): Vessel ID (vsl_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
