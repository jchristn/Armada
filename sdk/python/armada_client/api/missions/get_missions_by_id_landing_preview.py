from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.landing_preview_result import LandingPreviewResult


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/missions/{id}/landing-preview".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> LandingPreviewResult:
    if response.status_code == 200:
        response_200 = LandingPreviewResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> LandingPreviewResult:
    """Preview mission landing readiness

     Predicts how Armada would land this mission, including branch policy, check requirements, and likely
    blockers.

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
) -> LandingPreviewResult:
    """Preview mission landing readiness

     Predicts how Armada would land this mission, including branch policy, check requirements, and likely
    blockers.

    Args:
        id (str): Mission ID (msn_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
