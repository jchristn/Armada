import datetime
from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.chat_person_enumerate_request import ChatPersonEnumerateRequest
from ...models.enumeration_result_of_chat_person import EnumerationResultOfChatPerson
from ...models.post_chat_people_enumerate_order import PostChatPeopleEnumerateOrder
from ...types import UNSET, Unset
from ...wire import utc_text


def _get_kwargs(
    *,
    body: ChatPersonEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    connection_id: str | Unset = UNSET,
    user_id: str | Unset = UNSET,
    order: PostChatPeopleEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["connectionId"] = connection_id

    params["userId"] = user_id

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
        "url": "/api/v1/chat/people/enumerate",
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfChatPerson:
    if response.status_code == 200:
        response_200 = EnumerationResultOfChatPerson.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: ChatPersonEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    connection_id: str | Unset = UNSET,
    user_id: str | Unset = UNSET,
    order: PostChatPeopleEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfChatPerson:
    """Enumerate linked chat accounts

     Which chat account acts as which Armada user, newest first. A person sees their own accounts, and an
    admin those of the tenant. Filters: ConnectionId, and UserId for an admin.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        connection_id (str | Unset): Filter: connectionId
        user_id (str | Unset): Owner filter for an administrator
        order (PostChatPeopleEnumerateOrder | Unset): CreatedDescending (default) or
            CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        body (ChatPersonEnumerateRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            connection_id=connection_id,
            user_id=user_id,
            order=order,
            created_after=created_after,
            created_before=created_before,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: ChatPersonEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    connection_id: str | Unset = UNSET,
    user_id: str | Unset = UNSET,
    order: PostChatPeopleEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfChatPerson:
    """Enumerate linked chat accounts

     Which chat account acts as which Armada user, newest first. A person sees their own accounts, and an
    admin those of the tenant. Filters: ConnectionId, and UserId for an admin.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        connection_id (str | Unset): Filter: connectionId
        user_id (str | Unset): Owner filter for an administrator
        order (PostChatPeopleEnumerateOrder | Unset): CreatedDescending (default) or
            CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        body (ChatPersonEnumerateRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            connection_id=connection_id,
            user_id=user_id,
            order=order,
            created_after=created_after,
            created_before=created_before,
        ),
        _parse_response,
    )
