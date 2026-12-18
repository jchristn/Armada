from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_query import EnumerationQuery
from ...models.enumeration_result_of_proposal import EnumerationResultOfProposal
from ...models.post_conversations_by_id_proposals_enumerate_order import PostConversationsByIdProposalsEnumerateOrder
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: EnumerationQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    status: str | Unset = UNSET,
    order: PostConversationsByIdProposalsEnumerateOrder | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["status"] = status

    json_order: str | Unset = UNSET
    if not isinstance(order, Unset):
        json_order = order.value

    params["order"] = json_order

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/conversations/{id}/proposals/enumerate".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfProposal:
    if response.status_code == 200:
        response_200 = EnumerationResultOfProposal.from_dict(response.json())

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
    status: str | Unset = UNSET,
    order: PostConversationsByIdProposalsEnumerateOrder | Unset = UNSET,
) -> EnumerationResultOfProposal:
    """Enumerate a conversation's proposals

     One page of the conversation's action proposals, a pending one with the people who may approve it
    (Approvers), paged in the database: newest first (CreatedDescending, the default) or oldest first,
    id as the tie-break. Status filters by proposal status (for example Pending). Paging comes from the
    JSON body (EnumerationQuery) or the querystring (maxResults 1 to 1000, default 10, skip,
    continuationToken, order, status).

    Args:
        id (str): Conversation ID (ath_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        status (str | Unset): Filter: status
        order (PostConversationsByIdProposalsEnumerateOrder | Unset): CreatedDescending (default)
            or CreatedAscending
        body (EnumerationQuery | Unset):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            status=status,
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
    status: str | Unset = UNSET,
    order: PostConversationsByIdProposalsEnumerateOrder | Unset = UNSET,
) -> EnumerationResultOfProposal:
    """Enumerate a conversation's proposals

     One page of the conversation's action proposals, a pending one with the people who may approve it
    (Approvers), paged in the database: newest first (CreatedDescending, the default) or oldest first,
    id as the tie-break. Status filters by proposal status (for example Pending). Paging comes from the
    JSON body (EnumerationQuery) or the querystring (maxResults 1 to 1000, default 10, skip,
    continuationToken, order, status).

    Args:
        id (str): Conversation ID (ath_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        status (str | Unset): Filter: status
        order (PostConversationsByIdProposalsEnumerateOrder | Unset): CreatedDescending (default)
            or CreatedAscending
        body (EnumerationQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            status=status,
            order=order,
        ),
        _parse_response,
    )
