from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.project_profile_resolution_result import ProjectProfileResolutionResult
from ...types import UNSET, Unset


def _get_kwargs(
    vessel_id: str,
    *,
    project_profile_id: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["projectProfileId"] = project_profile_id

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/project-profiles/resolve/vessels/{vessel_id}".format(
            vessel_id=quote(str(vessel_id), safe=""),
        ),
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> ProjectProfileResolutionResult:
    if response.status_code == 200:
        response_200 = ProjectProfileResolutionResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    vessel_id: str,
    *,
    client: ArmadaClient,
    project_profile_id: str | Unset = UNSET,
) -> ProjectProfileResolutionResult:
    """Resolve the active project profile for a vessel

     Resolves the best matching active project profile for a vessel using vessel, fleet, then global
    precedence.

    Args:
        vessel_id (str): Vessel ID
        project_profile_id (str | Unset): Optional explicit project-profile override

    """

    return client.call(
        _get_kwargs(
            vessel_id=vessel_id,
            project_profile_id=project_profile_id,
        ),
        _parse_response,
    )


async def asyncio(
    vessel_id: str,
    *,
    client: ArmadaClient,
    project_profile_id: str | Unset = UNSET,
) -> ProjectProfileResolutionResult:
    """Resolve the active project profile for a vessel

     Resolves the best matching active project profile for a vessel using vessel, fleet, then global
    precedence.

    Args:
        vessel_id (str): Vessel ID
        project_profile_id (str | Unset): Optional explicit project-profile override

    """

    return await client.call_async(
        _get_kwargs(
            vessel_id=vessel_id,
            project_profile_id=project_profile_id,
        ),
        _parse_response,
    )
