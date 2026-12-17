from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.black_box_timeline_page import BlackBoxTimelinePage
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    order: str | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["order"] = order

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/blackbox/{id}/timeline".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> BlackBoxTimelinePage:
    if response.status_code == 200:
        response_200 = BlackBoxTimelinePage.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    order: str | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> BlackBoxTimelinePage:
    """Get an entry's combined timeline

     One page of one timeline merged from the entry (captured, enriched, analyzed, resolved) and its
    notes, the mission (or voyage) and its events, the dock, the merge queue entry, the captain's events
    in the mission's window and the Harbor link events. Oldest first unless order=CreatedDescending.
    Each source is capped at 200 items and the timeline at 1000 (sources and truncated say where a cut
    applied).

    Args:
        id (str): Black box entry ID (bbx_ prefix)
        order (str | Unset): CreatedAscending (default) or CreatedDescending
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same

    """

    return client.call(
        _get_kwargs(
            id=id,
            order=order,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    order: str | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> BlackBoxTimelinePage:
    """Get an entry's combined timeline

     One page of one timeline merged from the entry (captured, enriched, analyzed, resolved) and its
    notes, the mission (or voyage) and its events, the dock, the merge queue entry, the captain's events
    in the mission's window and the Harbor link events. Oldest first unless order=CreatedDescending.
    Each source is capped at 200 items and the timeline at 1000 (sources and truncated say where a cut
    applied).

    Args:
        id (str): Black box entry ID (bbx_ prefix)
        order (str | Unset): CreatedAscending (default) or CreatedDescending
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            order=order,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        ),
        _parse_response,
    )
