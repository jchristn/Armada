from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.vessel_git_status_response import VesselGitStatusResponse


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/vessels/{id}/git-status".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> VesselGitStatusResponse:
    if response.status_code == 200:
        response_200 = VesselGitStatusResponse.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> VesselGitStatusResponse:
    """Get vessel git status

     Returns commits ahead/behind the remote default branch for the vessel's working directory. The
    result (which fetches from the remote) is reused for up to two minutes, or 15 seconds when it is an
    error.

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
) -> VesselGitStatusResponse:
    """Get vessel git status

     Returns commits ahead/behind the remote default branch for the vessel's working directory. The
    result (which fetches from the remote) is reused for up to two minutes, or 15 seconds when it is an
    error.

    Args:
        id (str): Vessel ID (vsl_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
