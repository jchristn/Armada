from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.fleet_recommendation_apply_request import FleetRecommendationApplyRequest
from ...models.fleet_recommendation_apply_result import FleetRecommendationApplyResult


def _get_kwargs(
    id: str,
    *,
    body: FleetRecommendationApplyRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/vessels/import/batches/{id}/fleet-recommendations/apply".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> FleetRecommendationApplyResult:
    if response.status_code == 200:
        response_200 = FleetRecommendationApplyResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: FleetRecommendationApplyRequest,
) -> FleetRecommendationApplyResult:
    """Apply fleet recommendations

     Applies a (possibly edited) list of fleets to a batch: each fleet is reused when the tenant already
    has a fleet with the same name (case-insensitive) or created otherwise, and each listed vessel is
    assigned to it. Vessels must belong to the batch and may appear in only one fleet; fleets without
    vessels are skipped; a fleet named Uncategorized is never created and its vessels keep their current
    fleet. Marks the batch's categorization Applied. Requires TenantAdmin.

    Args:
        id (str): Batch ID (vib_ prefix)
        body (FleetRecommendationApplyRequest):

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
    body: FleetRecommendationApplyRequest,
) -> FleetRecommendationApplyResult:
    """Apply fleet recommendations

     Applies a (possibly edited) list of fleets to a batch: each fleet is reused when the tenant already
    has a fleet with the same name (case-insensitive) or created otherwise, and each listed vessel is
    assigned to it. Vessels must belong to the batch and may appear in only one fleet; fleets without
    vessels are skipped; a fleet named Uncategorized is never created and its vessels keep their current
    fleet. Marks the batch's categorization Applied. Requires TenantAdmin.

    Args:
        id (str): Batch ID (vib_ prefix)
        body (FleetRecommendationApplyRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
