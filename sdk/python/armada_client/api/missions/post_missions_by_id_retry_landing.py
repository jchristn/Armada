from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.mission_landing_result import MissionLandingResult


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/missions/{id}/retry-landing".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> MissionLandingResult:
    if response.status_code == 200:
        response_200 = MissionLandingResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> MissionLandingResult:
    """Retry landing for a mission

     Rebases the mission branch onto the current target and re-attempts landing. Only available for
    WorkProduced or LandingFailed missions.

    Args:
        id (str): Mission ID (msn_ prefix)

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
) -> MissionLandingResult:
    """Retry landing for a mission

     Rebases the mission branch onto the current target and re-attempts landing. Only available for
    WorkProduced or LandingFailed missions.

    Args:
        id (str): Mission ID (msn_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
