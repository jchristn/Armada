from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.captain_selection_history_query import CaptainSelectionHistoryQuery
from ...models.enumeration_result_of_captain_selection_decision_view import (
    EnumerationResultOfCaptainSelectionDecisionView,
)
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: CaptainSelectionHistoryQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    trigger: str | Unset = UNSET,
    outcome: str | Unset = UNSET,
    from_: str | Unset = UNSET,
    to: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["trigger"] = trigger

    params["outcome"] = outcome

    params["from"] = from_

    params["to"] = to

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/missions/{id}/captain-selection/history/enumerate".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfCaptainSelectionDecisionView:
    if response.status_code == 200:
        response_200 = EnumerationResultOfCaptainSelectionDecisionView.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: CaptainSelectionHistoryQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    trigger: str | Unset = UNSET,
    outcome: str | Unset = UNSET,
    from_: str | Unset = UNSET,
    to: str | Unset = UNSET,
) -> EnumerationResultOfCaptainSelectionDecisionView:
    """Read captain selection history

    Args:
        id (str): Mission or decision identifier
        max_results (int | Unset): Most records to return, 1 to 1000 (default 25)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        trigger (str | Unset): History filter; UTC range [from,to)
        outcome (str | Unset): History filter; UTC range [from,to)
        from_ (str | Unset): History filter; UTC range [from,to)
        to (str | Unset): History filter; UTC range [from,to)
        body (CaptainSelectionHistoryQuery | Unset):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            trigger=trigger,
            outcome=outcome,
            from_=from_,
            to=to,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: CaptainSelectionHistoryQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    trigger: str | Unset = UNSET,
    outcome: str | Unset = UNSET,
    from_: str | Unset = UNSET,
    to: str | Unset = UNSET,
) -> EnumerationResultOfCaptainSelectionDecisionView:
    """Read captain selection history

    Args:
        id (str): Mission or decision identifier
        max_results (int | Unset): Most records to return, 1 to 1000 (default 25)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        trigger (str | Unset): History filter; UTC range [from,to)
        outcome (str | Unset): History filter; UTC range [from,to)
        from_ (str | Unset): History filter; UTC range [from,to)
        to (str | Unset): History filter; UTC range [from,to)
        body (CaptainSelectionHistoryQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            trigger=trigger,
            outcome=outcome,
            from_=from_,
            to=to,
        ),
        _parse_response,
    )
