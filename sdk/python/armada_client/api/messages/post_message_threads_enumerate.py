import datetime
from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_message_thread import EnumerationResultOfMessageThread
from ...models.message_thread_enumerate_request import MessageThreadEnumerateRequest
from ...models.post_message_threads_enumerate_order import PostMessageThreadsEnumerateOrder
from ...types import UNSET, Unset
from ...wire import utc_text


def _get_kwargs(
    *,
    body: MessageThreadEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    employee_id: str | Unset = UNSET,
    lineage_id: str | Unset = UNSET,
    status: str | Unset = UNSET,
    order: PostMessageThreadsEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["employeeId"] = employee_id

    params["lineageId"] = lineage_id

    params["status"] = status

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
        "url": "/api/v1/message-threads/enumerate",
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfMessageThread:
    if response.status_code == 200:
        response_200 = EnumerationResultOfMessageThread.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: MessageThreadEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    employee_id: str | Unset = UNSET,
    lineage_id: str | Unset = UNSET,
    status: str | Unset = UNSET,
    order: PostMessageThreadsEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfMessageThread:
    """Enumerate message threads

     One page of threads, newest first. Filters: Status (Open or Closed), EmployeeId (takes part),
    LineageId and the created-time range. Query string values override the body.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        employee_id (str | Unset): Filter: employeeId
        lineage_id (str | Unset): Filter: lineageId
        status (str | Unset): Filter: status
        order (PostMessageThreadsEnumerateOrder | Unset): CreatedDescending (default) or
            CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        body (MessageThreadEnumerateRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            employee_id=employee_id,
            lineage_id=lineage_id,
            status=status,
            order=order,
            created_after=created_after,
            created_before=created_before,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: MessageThreadEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    employee_id: str | Unset = UNSET,
    lineage_id: str | Unset = UNSET,
    status: str | Unset = UNSET,
    order: PostMessageThreadsEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfMessageThread:
    """Enumerate message threads

     One page of threads, newest first. Filters: Status (Open or Closed), EmployeeId (takes part),
    LineageId and the created-time range. Query string values override the body.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        employee_id (str | Unset): Filter: employeeId
        lineage_id (str | Unset): Filter: lineageId
        status (str | Unset): Filter: status
        order (PostMessageThreadsEnumerateOrder | Unset): CreatedDescending (default) or
            CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        body (MessageThreadEnumerateRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            employee_id=employee_id,
            lineage_id=lineage_id,
            status=status,
            order=order,
            created_after=created_after,
            created_before=created_before,
        ),
        _parse_response,
    )
