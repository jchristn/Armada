from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.vessel_release_settings import VesselReleaseSettings
from ...models.vessel_release_settings_input import VesselReleaseSettingsInput


def _get_kwargs(
    id: str,
    *,
    body: VesselReleaseSettingsInput,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/vessels/{id}/release-settings".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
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
    body: VesselReleaseSettingsInput,
) -> VesselReleaseSettings:
    """Update how a vessel is released

     Tenant admins, as a person. Each location is a file inside the repository and a regular expression
    with a group around the version. The tag pattern names {version} once.

    Args:
        id (str): Vessel ID (vsl_ prefix)
        body (VesselReleaseSettingsInput):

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
    body: VesselReleaseSettingsInput,
) -> VesselReleaseSettings:
    """Update how a vessel is released

     Tenant admins, as a person. Each location is a file inside the repository and a regular expression
    with a group around the version. The tag pattern names {version} once.

    Args:
        id (str): Vessel ID (vsl_ prefix)
        body (VesselReleaseSettingsInput):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
