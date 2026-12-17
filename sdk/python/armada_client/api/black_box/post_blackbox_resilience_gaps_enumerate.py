from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.black_box_resilience_gap_request import BlackBoxResilienceGapRequest
from ...models.enumeration_result_of_black_box_resilience_gap import EnumerationResultOfBlackBoxResilienceGap
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: BlackBoxResilienceGapRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/blackbox/resilience-gaps/enumerate",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfBlackBoxResilienceGap:
    if response.status_code == 200:
        response_200 = EnumerationResultOfBlackBoxResilienceGap.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: BlackBoxResilienceGapRequest | Unset = UNSET,
) -> EnumerationResultOfBlackBoxResilienceGap:
    """Enumerate Armada resilience gaps

     One page (at most 50) of failure modes in Armada's own handoff and landing that the black box
    triaged ArmadaDefect, grouped by fingerprint and most severe first within the page: occurrences,
    open count, first and last seen, Armada versions, severity escalated by recurrence, selfHealable,
    suspected, the detection gap, the top proposed Armada change and the newest entry. Filters:
    vesselId, resolution, phase, createdAfter, createdBefore.

    Args:
        body (BlackBoxResilienceGapRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: BlackBoxResilienceGapRequest | Unset = UNSET,
) -> EnumerationResultOfBlackBoxResilienceGap:
    """Enumerate Armada resilience gaps

     One page (at most 50) of failure modes in Armada's own handoff and landing that the black box
    triaged ArmadaDefect, grouped by fingerprint and most severe first within the page: occurrences,
    open count, first and last seen, Armada versions, severity escalated by recurrence, selfHealable,
    suspected, the detection gap, the top proposed Armada change and the newest entry. Filters:
    vesselId, resolution, phase, createdAfter, createdBefore.

    Args:
        body (BlackBoxResilienceGapRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
