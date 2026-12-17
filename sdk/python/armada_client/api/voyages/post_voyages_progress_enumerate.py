from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_query import EnumerationQuery
from ...models.enumeration_result_of_voyage_progress import EnumerationResultOfVoyageProgress
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: EnumerationQuery | Unset = UNSET,
    include_blockers: bool | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["includeBlockers"] = include_blockers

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
        body (EnumerationQuery | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
            include_blockers=include_blockers,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
    include_blockers: bool | Unset = UNSET,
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
        body (EnumerationQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            include_blockers=include_blockers,
        ),
        _parse_response,
    )
