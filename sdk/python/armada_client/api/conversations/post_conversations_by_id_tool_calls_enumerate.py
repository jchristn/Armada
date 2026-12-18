from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.conversation_tool_call_query import ConversationToolCallQuery
from ...models.enumeration_result_of_conversation_tool_call import EnumerationResultOfConversationToolCall
from ...models.post_conversations_by_id_tool_calls_enumerate_order import PostConversationsByIdToolCallsEnumerateOrder
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: ConversationToolCallQuery,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    message_id: str | Unset = UNSET,
    turn_id: str | Unset = UNSET,
    order: PostConversationsByIdToolCallsEnumerateOrder | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["messageId"] = message_id

    params["turnId"] = turn_id

    json_order: str | Unset = UNSET
    if not isinstance(order, Unset):
        json_order = order.value

    params["order"] = json_order

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/conversations/{id}/tool-calls/enumerate".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfConversationToolCall:
    if response.status_code == 200:
        response_200 = EnumerationResultOfConversationToolCall.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: ConversationToolCallQuery,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    message_id: str | Unset = UNSET,
    turn_id: str | Unset = UNSET,
    order: PostConversationsByIdToolCallsEnumerateOrder | Unset = UNSET,
) -> EnumerationResultOfConversationToolCall:
    """Enumerate tool calls

     One page of the tool calls the captain made: while writing one message (MessageId), or in the
    running turn so far (TurnId; they are stored with the reply when the turn ends, and a turn that is
    not running returns an empty page). Name one of the two. Newest first (CreatedDescending, the
    default) or the order they were made in (CreatedAscending), id as the tie-break. Paging comes from
    the JSON body or the querystring (maxResults 1 to 1000, default 10, skip, continuationToken, order).

    Args:
        id (str): Conversation ID (ath_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        message_id (str | Unset): Filter: messageId
        turn_id (str | Unset): Filter: turnId
        order (PostConversationsByIdToolCallsEnumerateOrder | Unset): CreatedDescending (default)
            or CreatedAscending
        body (ConversationToolCallQuery):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            message_id=message_id,
            turn_id=turn_id,
            order=order,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: ConversationToolCallQuery,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    message_id: str | Unset = UNSET,
    turn_id: str | Unset = UNSET,
    order: PostConversationsByIdToolCallsEnumerateOrder | Unset = UNSET,
) -> EnumerationResultOfConversationToolCall:
    """Enumerate tool calls

     One page of the tool calls the captain made: while writing one message (MessageId), or in the
    running turn so far (TurnId; they are stored with the reply when the turn ends, and a turn that is
    not running returns an empty page). Name one of the two. Newest first (CreatedDescending, the
    default) or the order they were made in (CreatedAscending), id as the tie-break. Paging comes from
    the JSON body or the querystring (maxResults 1 to 1000, default 10, skip, continuationToken, order).

    Args:
        id (str): Conversation ID (ath_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        message_id (str | Unset): Filter: messageId
        turn_id (str | Unset): Filter: turnId
        order (PostConversationsByIdToolCallsEnumerateOrder | Unset): CreatedDescending (default)
            or CreatedAscending
        body (ConversationToolCallQuery):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            message_id=message_id,
            turn_id=turn_id,
            order=order,
        ),
        _parse_response,
    )
