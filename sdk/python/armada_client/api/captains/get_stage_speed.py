from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.stage_speed_report import StageSpeedReport
from ...types import UNSET, Unset


def _get_kwargs(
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
        "url": "/api/v1/stage-speed",
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> StageSpeedReport:
    if response.status_code == 200:
        response_200 = StageSpeedReport.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    employee: str | Unset = UNSET,
    duty: str | Unset = UNSET,
) -> StageSpeedReport:
    """Observed stage speed of every captain

     Returns the observed stage duration per employee of every captain with completed stages in the
    caller's tenant (every tenant for an administrator): p50, p95, samples, the fleet median per
    employee and a Slow flag when a captain's p50 is more than 5 times it. The captain list shows the
    slow chip from it.

    Args:
        employee (str | Unset): Employee ID or name
        duty (str | Unset): Duty, for example Build or Judge

    """

    return client.call(
        _get_kwargs(
            employee=employee,
            duty=duty,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    employee: str | Unset = UNSET,
    duty: str | Unset = UNSET,
) -> StageSpeedReport:
    """Observed stage speed of every captain

     Returns the observed stage duration per employee of every captain with completed stages in the
    caller's tenant (every tenant for an administrator): p50, p95, samples, the fleet median per
    employee and a Slow flag when a captain's p50 is more than 5 times it. The captain list shows the
    slow chip from it.

    Args:
        employee (str | Unset): Employee ID or name
        duty (str | Unset): Duty, for example Build or Judge

    """

    return await client.call_async(
        _get_kwargs(
            employee=employee,
            duty=duty,
        ),
        _parse_response,
    )
