from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.fleet_recommendation_apply_request import FleetRecommendationApplyRequest
from ...models.fleet_recommendation_apply_result import FleetRecommendationApplyResult
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: FleetRecommendationApplyRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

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


def _parse_response(response: httpx2.Response) -> FleetRecommendationApplyResult | IdempotentReplayNotice:
    if response.status_code == 200:
        response_200 = FleetRecommendationApplyResult.from_dict(response.json())

        return response_200

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: FleetRecommendationApplyRequest,
    idempotency_key: str | Unset = UNSET,
) -> FleetRecommendationApplyResult | IdempotentReplayNotice:
    """Apply fleet recommendations

     Applies a (possibly edited) list of fleets to a batch: each fleet is reused when the tenant already
    has a fleet with the same name (case-insensitive) or created otherwise, and each listed vessel is
    assigned to it. Vessels must belong to the batch and may appear in only one fleet; fleets without
    vessels are skipped; a fleet named Uncategorized is never created and its vessels keep their current
    fleet. Marks the batch's categorization Applied. Requires TenantAdmin.

    Args:
        id (str): Batch ID (vib_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (FleetRecommendationApplyRequest):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: FleetRecommendationApplyRequest,
    idempotency_key: str | Unset = UNSET,
) -> FleetRecommendationApplyResult | IdempotentReplayNotice:
    """Apply fleet recommendations

     Applies a (possibly edited) list of fleets to a batch: each fleet is reused when the tenant already
    has a fleet with the same name (case-insensitive) or created otherwise, and each listed vessel is
    assigned to it. Vessels must belong to the batch and may appear in only one fleet; fleets without
    vessels are skipped; a fleet named Uncategorized is never created and its vessels keep their current
    fleet. Marks the batch's categorization Applied. Requires TenantAdmin.

    Args:
        id (str): Batch ID (vib_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (FleetRecommendationApplyRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
