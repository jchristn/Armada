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
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/blackbox/enumerate",
        "params": params,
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
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> EnumerationResultOfBlackBoxEntrySummary:
    """Enumerate black box entries

     POST twin of GET /api/v1/blackbox: the filters and paging in the body (BlackBoxEnumerateRequest:
    vesselId, voyageId, missionId, captainId, fleetId, phase, step, kind, triage, resolution, state,
    captureMode, subjectType, fingerprint, pinned, isCurrent, path, harborId, createdAfter,
    createdBefore, maxResults, skip, continuationToken, order); maxResults, skip and continuationToken
    in the querystring override the body.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        body (BlackBoxEnumerateRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: BlackBoxEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> EnumerationResultOfBlackBoxEntrySummary:
    """Enumerate black box entries

     POST twin of GET /api/v1/blackbox: the filters and paging in the body (BlackBoxEnumerateRequest:
    vesselId, voyageId, missionId, captainId, fleetId, phase, step, kind, triage, resolution, state,
    captureMode, subjectType, fingerprint, pinned, isCurrent, path, harborId, createdAfter,
    createdBefore, maxResults, skip, continuationToken, order); maxResults, skip and continuationToken
    in the querystring override the body.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        body (BlackBoxEnumerateRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        ),
        _parse_response,
    )
