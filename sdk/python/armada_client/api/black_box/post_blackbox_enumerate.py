from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.black_box_enumerate_request import BlackBoxEnumerateRequest
from ...models.enumeration_result_of_black_box_entry_summary import EnumerationResultOfBlackBoxEntrySummary
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: BlackBoxEnumerateRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/blackbox/enumerate",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfBlackBoxEntrySummary:
    if response.status_code == 200:
        response_200 = EnumerationResultOfBlackBoxEntrySummary.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: BlackBoxEnumerateRequest | Unset = UNSET,
) -> EnumerationResultOfBlackBoxEntrySummary:
    """Enumerate black box entries

     POST twin of GET /api/v1/blackbox: the filters and paging in the body (BlackBoxEnumerateRequest:
    vesselId, voyageId, missionId, captainId, fleetId, phase, step, kind, triage, resolution, state,
    captureMode, subjectType, fingerprint, pinned, isCurrent, path, harborId, createdAfter,
    createdBefore, maxResults, skip, continuationToken, order); maxResults, skip and continuationToken
    in the querystring override the body.

    Args:
        body (BlackBoxEnumerateRequest | Unset):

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
    body: BlackBoxEnumerateRequest | Unset = UNSET,
) -> EnumerationResultOfBlackBoxEntrySummary:
    """Enumerate black box entries

     POST twin of GET /api/v1/blackbox: the filters and paging in the body (BlackBoxEnumerateRequest:
    vesselId, voyageId, missionId, captainId, fleetId, phase, step, kind, triage, resolution, state,
    captureMode, subjectType, fingerprint, pinned, isCurrent, path, harborId, createdAfter,
    createdBefore, maxResults, skip, continuationToken, order); maxResults, skip and continuationToken
    in the querystring override the body.

    Args:
        body (BlackBoxEnumerateRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
