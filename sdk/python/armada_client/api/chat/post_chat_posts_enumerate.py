import datetime
from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.chat_post_enumerate_request import ChatPostEnumerateRequest
from ...models.enumeration_result_of_chat_post import EnumerationResultOfChatPost
from ...models.post_chat_posts_enumerate_order import PostChatPostsEnumerateOrder
from ...models.post_chat_posts_enumerate_state import PostChatPostsEnumerateState
from ...types import UNSET, Unset
from ...wire import utc_text


def _get_kwargs(
    *,
    body: ChatPostEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    connection_id: str | Unset = UNSET,
    state: PostChatPostsEnumerateState | Unset = UNSET,
    order: PostChatPostsEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["connectionId"] = connection_id

    json_state: str | Unset = UNSET
    if not isinstance(state, Unset):
        json_state = state.value

    params["state"] = json_state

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

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/chat/posts/enumerate",
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfChatPost:
    if response.status_code == 200:
        response_200 = EnumerationResultOfChatPost.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: ChatPostEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    connection_id: str | Unset = UNSET,
    state: PostChatPostsEnumerateState | Unset = UNSET,
    order: PostChatPostsEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfChatPost:
    """Enumerate chat posts

     What Armada posted or tried to, newest first: its State (Waiting, Sending, Sent, Undelivered), and
    why a post waits or was not delivered (ErrorCode, Error). Filters: ConnectionId and State. Tenant
    admins.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        connection_id (str | Unset): Filter: connectionId
        state (PostChatPostsEnumerateState | Unset): Filter: state
        order (PostChatPostsEnumerateOrder | Unset): CreatedDescending (default) or
            CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        body (ChatPostEnumerateRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            connection_id=connection_id,
            state=state,
            order=order,
            created_after=created_after,
            created_before=created_before,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: ChatPostEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    connection_id: str | Unset = UNSET,
    state: PostChatPostsEnumerateState | Unset = UNSET,
    order: PostChatPostsEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfChatPost:
    """Enumerate chat posts

     What Armada posted or tried to, newest first: its State (Waiting, Sending, Sent, Undelivered), and
    why a post waits or was not delivered (ErrorCode, Error). Filters: ConnectionId and State. Tenant
    admins.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        connection_id (str | Unset): Filter: connectionId
        state (PostChatPostsEnumerateState | Unset): Filter: state
        order (PostChatPostsEnumerateOrder | Unset): CreatedDescending (default) or
            CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        body (ChatPostEnumerateRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            connection_id=connection_id,
            state=state,
            order=order,
            created_after=created_after,
            created_before=created_before,
        ),
        _parse_response,
    )
