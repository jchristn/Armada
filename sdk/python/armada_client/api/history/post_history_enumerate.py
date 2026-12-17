from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_historical_timeline_entry import EnumerationResultOfHistoricalTimelineEntry
from ...models.historical_timeline_query import HistoricalTimelineQuery
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: HistoricalTimelineQuery | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/history/enumerate",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfHistoricalTimelineEntry:
    if response.status_code == 200:
        response_200 = EnumerationResultOfHistoricalTimelineEntry.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: HistoricalTimelineQuery | Unset = UNSET,
) -> EnumerationResultOfHistoricalTimelineEntry:
    """Enumerate historical timeline entries

     One page of the unified cross-entity timeline using a JSON body (HistoricalTimelineQuery: the
    standard EnumerationQuery paging and Order plus the timeline filters) and optional querystring
    overrides. MaxResults is 1 to 1000 (default 50); TotalRecords counts every matching entry; ordering
    is by occurrence time with a stable tie-break, so consecutive pages never overlap.

    Args:
        body (HistoricalTimelineQuery | Unset):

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
    body: HistoricalTimelineQuery | Unset = UNSET,
) -> EnumerationResultOfHistoricalTimelineEntry:
    """Enumerate historical timeline entries

     One page of the unified cross-entity timeline using a JSON body (HistoricalTimelineQuery: the
    standard EnumerationQuery paging and Order plus the timeline filters) and optional querystring
    overrides. MaxResults is 1 to 1000 (default 50); TotalRecords counts every matching entry; ordering
    is by occurrence time with a stable tie-break, so consecutive pages never overlap.

    Args:
        body (HistoricalTimelineQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
