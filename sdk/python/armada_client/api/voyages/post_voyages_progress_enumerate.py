import datetime
from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_query import EnumerationQuery
from ...models.enumeration_result_of_voyage_progress import EnumerationResultOfVoyageProgress
from ...models.post_voyages_progress_enumerate_order import PostVoyagesProgressEnumerateOrder
from ...types import UNSET, Unset
from ...wire import utc_text


def _get_kwargs(
    *,
    body: EnumerationQuery | Unset = UNSET,
    include_blockers: bool | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    order: PostVoyagesProgressEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
    search: str | Unset = UNSET,
    status: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["includeBlockers"] = include_blockers

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    json_order: str | Unset = UNSET
    if not isinstance(order, Unset):
        json_order = order.value

    params["order"] = json_order

    json_created_after: str | Unset = UNSET
    if not isinstance(created_after, Unset):
        json_created_after = utc_text(created_after)
    params["createdAfter"] = json_created_after

    json_created_before: str | Unset = UNSET
    if not isinstance(created_before, Unset):
        json_created_before = utc_text(created_before)
    params["createdBefore"] = json_created_before

    params["search"] = search

    params["status"] = status

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/voyages/progress/enumerate",
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfVoyageProgress:
    if response.status_code == 200:
        response_200 = EnumerationResultOfVoyageProgress.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
    include_blockers: bool | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    order: PostVoyagesProgressEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
    search: str | Unset = UNSET,
    status: str | Unset = UNSET,
) -> EnumerationResultOfVoyageProgress:
    """Enumerate voyage progress

     One page of voyages with mission counts (VoyageProgress), paged in the database. With no status
    filter the view is the active voyages: InProgress first, then Open, newest first within each (the
    voyages the status snapshot counts in ActiveVoyages). A status filter selects one voyage status.
    Paging and filters come from the JSON body (EnumerationQuery) or the querystring (maxResults 1 to
    1000, default 10, skip, continuationToken, status, order). The missions of a voyage are read with
    POST /api/v1/missions/enumerate and voyageId. With the querystring includeBlockers=true each voyage
    carries Blockers (VoyageBlockerReport); the page size is then at most 100 (400 above).

    Args:
        include_blockers (bool | Unset): true to add each voyage's Blockers (VoyageBlockerReport);
            maxResults at most 100
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        order (PostVoyagesProgressEnumerateOrder | Unset): CreatedDescending (default) or
            CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        search (str | Unset): Filter: search
        status (str | Unset): Filter: status
        body (EnumerationQuery | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
            include_blockers=include_blockers,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            order=order,
            created_after=created_after,
            created_before=created_before,
            search=search,
            status=status,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
    include_blockers: bool | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    order: PostVoyagesProgressEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
    search: str | Unset = UNSET,
    status: str | Unset = UNSET,
) -> EnumerationResultOfVoyageProgress:
    """Enumerate voyage progress

     One page of voyages with mission counts (VoyageProgress), paged in the database. With no status
    filter the view is the active voyages: InProgress first, then Open, newest first within each (the
    voyages the status snapshot counts in ActiveVoyages). A status filter selects one voyage status.
    Paging and filters come from the JSON body (EnumerationQuery) or the querystring (maxResults 1 to
    1000, default 10, skip, continuationToken, status, order). The missions of a voyage are read with
    POST /api/v1/missions/enumerate and voyageId. With the querystring includeBlockers=true each voyage
    carries Blockers (VoyageBlockerReport); the page size is then at most 100 (400 above).

    Args:
        include_blockers (bool | Unset): true to add each voyage's Blockers (VoyageBlockerReport);
            maxResults at most 100
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        order (PostVoyagesProgressEnumerateOrder | Unset): CreatedDescending (default) or
            CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        search (str | Unset): Filter: search
        status (str | Unset): Filter: status
        body (EnumerationQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            include_blockers=include_blockers,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            order=order,
            created_after=created_after,
            created_before=created_before,
            search=search,
            status=status,
        ),
        _parse_response,
    )
