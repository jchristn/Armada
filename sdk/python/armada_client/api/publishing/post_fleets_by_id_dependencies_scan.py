from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.fleet_dependency_scan_result import FleetDependencyScanResult


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/fleets/{id}/dependencies/scan".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> FleetDependencyScanResult:
    if response.status_code == 200:
        response_200 = FleetDependencyScanResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> FleetDependencyScanResult:
    """Scan a fleet's manifests

     Reads the project files, package.json, Python requirements and Dockerfile base images of every
    active vessel of the fleet at its default branch, and stores what each publishes and uses. Nothing
    is built or fetched. Unread names what could not be read.

    Args:
        id (str): Fleet ID (flt_ prefix)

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
) -> FleetDependencyScanResult:
    """Scan a fleet's manifests

     Reads the project files, package.json, Python requirements and Dockerfile base images of every
    active vessel of the fleet at its default branch, and stores what each publishes and uses. Nothing
    is built or fetched. Unread names what could not be read.

    Args:
        id (str): Fleet ID (flt_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
