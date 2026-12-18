from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_query import EnumerationQuery
from ...models.enumeration_result_of_objective_refinement_message import EnumerationResultOfObjectiveRefinementMessage
from ...models.post_objective_refinement_sessions_by_id_messages_enumerate_order import (
    PostObjectiveRefinementSessionsByIdMessagesEnumerateOrder,
)
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: EnumerationQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    order: PostObjectiveRefinementSessionsByIdMessagesEnumerateOrder | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    json_order: str | Unset = UNSET
    if not isinstance(order, Unset):
        json_order = order.value

    params["order"] = json_order

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/objective-refinement-sessions/{id}/messages/enumerate".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfObjectiveRefinementMessage:
    if response.status_code == 200:
        response_200 = EnumerationResultOfObjectiveRefinementMessage.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    order: PostObjectiveRefinementSessionsByIdMessagesEnumerateOrder | Unset = UNSET,
) -> EnumerationResultOfObjectiveRefinementMessage:
    """Enumerate an objective refinement session's transcript

     One page of the session's messages, paged in the database: newest first (CreatedDescending, the
    default) or oldest first (CreatedAscending), by sequence with the id as the tie-break. TotalRecords
    is the transcript length. Paging comes from the JSON body (EnumerationQuery) or the querystring
    (maxResults 1 to 1000, default 10, skip, continuationToken, order).

    Args:
        id (str): Objective refinement session ID (ors_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        order (PostObjectiveRefinementSessionsByIdMessagesEnumerateOrder | Unset):
            CreatedDescending (default) or CreatedAscending
        body (EnumerationQuery | Unset):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            order=order,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    order: PostObjectiveRefinementSessionsByIdMessagesEnumerateOrder | Unset = UNSET,
) -> EnumerationResultOfObjectiveRefinementMessage:
    """Enumerate an objective refinement session's transcript

     One page of the session's messages, paged in the database: newest first (CreatedDescending, the
    default) or oldest first (CreatedAscending), by sequence with the id as the tie-break. TotalRecords
    is the transcript length. Paging comes from the JSON body (EnumerationQuery) or the querystring
    (maxResults 1 to 1000, default 10, skip, continuationToken, order).

    Args:
        id (str): Objective refinement session ID (ors_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        order (PostObjectiveRefinementSessionsByIdMessagesEnumerateOrder | Unset):
            CreatedDescending (default) or CreatedAscending
        body (EnumerationQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            order=order,
        ),
        _parse_response,
    )
