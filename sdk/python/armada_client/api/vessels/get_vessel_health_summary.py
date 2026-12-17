from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.vessel_health_summary import VesselHealthSummary


def _get_kwargs() -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/vessel-health/summary",
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> VesselHealthSummary:
    if response.status_code == 200:
        response_200 = VesselHealthSummary.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
) -> VesselHealthSummary:
    """Vessel health summary

     KPI counts by effective overall status for the caller's tenant (active vessels only), plus not-
    evaluated, outdated-major, and high-or-critical-vulnerability vessel counts.

    """

    return client.call(_get_kwargs(), _parse_response)


async def asyncio(
    *,
    client: ArmadaClient,
) -> VesselHealthSummary:
    """Vessel health summary

     KPI counts by effective overall status for the caller's tenant (active vessels only), plus not-
    evaluated, outdated-major, and high-or-critical-vulnerability vessel counts.

    """

    return await client.call_async(_get_kwargs(), _parse_response)
