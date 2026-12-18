from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_query import EnumerationQuery
from ...models.enumeration_result_of_tracked_work_target_snapshot import EnumerationResultOfTrackedWorkTargetSnapshot
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    work_id: str,
    *,
    body: EnumerationQuery | Unset = UNSET,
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
        "url": "/api/v1/conversations/{id}/work/{work_id}/targets/enumerate".format(
            id=quote(str(id), safe=""),
            work_id=quote(str(work_id), safe=""),
        ),
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfTrackedWorkTargetSnapshot:
    if response.status_code == 200:
        response_200 = EnumerationResultOfTrackedWorkTargetSnapshot.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    work_id: str,
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> EnumerationResultOfTrackedWorkTargetSnapshot:
    """Enumerate a tracked fleet action run's targets

     One page of the target rows of a tracked fleet action run (one per vessel, by vessel name then id),
    paged in the database. Other work types are 400. Paging comes from the JSON body (EnumerationQuery)
    or the querystring (maxResults 1 to 1000, default 10, skip, continuationToken).

    Args:
        id (str): Conversation ID (ath_ prefix)
        work_id (str): Tracked work ID (atw_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        body (EnumerationQuery | Unset):

    """

    return client.call(
        _get_kwargs(
            id=id,
            work_id=work_id,
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    work_id: str,
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> EnumerationResultOfTrackedWorkTargetSnapshot:
    """Enumerate a tracked fleet action run's targets

     One page of the target rows of a tracked fleet action run (one per vessel, by vessel name then id),
    paged in the database. Other work types are 400. Paging comes from the JSON body (EnumerationQuery)
    or the querystring (maxResults 1 to 1000, default 10, skip, continuationToken).

    Args:
        id (str): Conversation ID (ath_ prefix)
        work_id (str): Tracked work ID (atw_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        body (EnumerationQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            work_id=work_id,
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        ),
        _parse_response,
    )
