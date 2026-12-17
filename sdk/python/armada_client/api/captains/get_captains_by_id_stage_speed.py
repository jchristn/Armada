from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.captain_stage_speed import CaptainStageSpeed
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    employee: str | Unset = UNSET,
    duty: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["employee"] = employee

    params["duty"] = duty

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/captains/{id}/stage-speed".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> CaptainStageSpeed:
    if response.status_code == 200:
        response_200 = CaptainStageSpeed.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    employee: str | Unset = UNSET,
    duty: str | Unset = UNSET,
) -> CaptainStageSpeed:
    """Observed stage speed of a captain

     Returns the captain's observed stage duration per employee (p50, p95, samples) over its most recent
    completed stages (StageDurationObservationWindow, default 50), with the fleet median and a Slow flag
    when its p50 is more than 5 times the fleet median. Routing breaks ties by it and the Fastest
    strategy ranks by it.

    Args:
        id (str): Captain ID (cpt_ prefix)
        employee (str | Unset): Employee ID or name
        duty (str | Unset): Duty, for example Build or Judge

    """

    return client.call(
        _get_kwargs(
            id=id,
            employee=employee,
            duty=duty,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    employee: str | Unset = UNSET,
    duty: str | Unset = UNSET,
) -> CaptainStageSpeed:
    """Observed stage speed of a captain

     Returns the captain's observed stage duration per employee (p50, p95, samples) over its most recent
    completed stages (StageDurationObservationWindow, default 50), with the fleet median and a Slow flag
    when its p50 is more than 5 times the fleet median. Routing breaks ties by it and the Fastest
    strategy ranks by it.

    Args:
        id (str): Captain ID (cpt_ prefix)
        employee (str | Unset): Employee ID or name
        duty (str | Unset): Duty, for example Build or Judge

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            employee=employee,
            duty=duty,
        ),
        _parse_response,
    )
