from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_request_history_entry import EnumerationResultOfRequestHistoryEntry
from ...models.request_history_query import RequestHistoryQuery
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: RequestHistoryQuery | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/request-history/enumerate",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfRequestHistoryEntry:
    if response.status_code == 200:
        response_200 = EnumerationResultOfRequestHistoryEntry.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: RequestHistoryQuery | Unset = UNSET,
) -> EnumerationResultOfRequestHistoryEntry:
    """Enumerate request-history entries

     One page of request-history entries scoped to the authenticated caller. The JSON body
    (RequestHistoryQuery) carries the filters, MaxResults (1 to 1000, default 25), Skip and
    ContinuationToken; querystring values override it.

    Args:
        body (RequestHistoryQuery | Unset):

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
    body: RequestHistoryQuery | Unset = UNSET,
) -> EnumerationResultOfRequestHistoryEntry:
    """Enumerate request-history entries

     One page of request-history entries scoped to the authenticated caller. The JSON body
    (RequestHistoryQuery) carries the filters, MaxResults (1 to 1000, default 25), Skip and
    ContinuationToken; querystring values override it.

    Args:
        body (RequestHistoryQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
