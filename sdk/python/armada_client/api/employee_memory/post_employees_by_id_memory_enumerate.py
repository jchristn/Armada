import datetime
from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.employee_memory_enumerate_request import EmployeeMemoryEnumerateRequest
from ...models.enumeration_result_of_memory import EnumerationResultOfMemory
from ...models.post_employees_by_id_memory_enumerate_memory_scope import PostEmployeesByIdMemoryEnumerateMemoryScope
from ...models.post_employees_by_id_memory_enumerate_order import PostEmployeesByIdMemoryEnumerateOrder
from ...models.post_employees_by_id_memory_enumerate_sort_by import PostEmployeesByIdMemoryEnumerateSortBy
from ...models.post_employees_by_id_memory_enumerate_type import PostEmployeesByIdMemoryEnumerateType
from ...types import UNSET, Unset
from ...wire import utc_text


def _get_kwargs(
    id: str,
    *,
    body: EmployeeMemoryEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    reads: bool | Unset = UNSET,
    search: str | Unset = UNSET,
    type_: PostEmployeesByIdMemoryEnumerateType | Unset = UNSET,
    topic: str | Unset = UNSET,
    topic_contains: str | Unset = UNSET,
    vessel_name: str | Unset = UNSET,
    summary_contains: str | Unset = UNSET,
    min_salience: float | Unset = UNSET,
    sort_by: PostEmployeesByIdMemoryEnumerateSortBy | Unset = UNSET,
    memory_scope: PostEmployeesByIdMemoryEnumerateMemoryScope | Unset = UNSET,
    pinned: bool | Unset = UNSET,
    key: str | Unset = UNSET,
    lineage_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    order: PostEmployeesByIdMemoryEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["reads"] = reads

    params["search"] = search

    json_type_: str | Unset = UNSET
    if not isinstance(type_, Unset):
        json_type_ = type_.value

    params["type"] = json_type_

    params["topic"] = topic

    params["topicContains"] = topic_contains

    params["vesselName"] = vessel_name

    params["summaryContains"] = summary_contains

    params["minSalience"] = min_salience

    json_sort_by: str | Unset = UNSET
    if not isinstance(sort_by, Unset):
        json_sort_by = sort_by.value

    params["sortBy"] = json_sort_by

    json_memory_scope: str | Unset = UNSET
    if not isinstance(memory_scope, Unset):
        json_memory_scope = memory_scope.value

    params["memoryScope"] = json_memory_scope

    params["pinned"] = pinned

    params["key"] = key

    params["lineageId"] = lineage_id

    params["vesselId"] = vessel_id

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
        "url": "/api/v1/employees/{id}/memory/enumerate".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfMemory:
    if response.status_code == 200:
        response_200 = EnumerationResultOfMemory.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: EmployeeMemoryEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    reads: bool | Unset = UNSET,
    search: str | Unset = UNSET,
    type_: PostEmployeesByIdMemoryEnumerateType | Unset = UNSET,
    topic: str | Unset = UNSET,
    topic_contains: str | Unset = UNSET,
    vessel_name: str | Unset = UNSET,
    summary_contains: str | Unset = UNSET,
    min_salience: float | Unset = UNSET,
    sort_by: PostEmployeesByIdMemoryEnumerateSortBy | Unset = UNSET,
    memory_scope: PostEmployeesByIdMemoryEnumerateMemoryScope | Unset = UNSET,
    pinned: bool | Unset = UNSET,
    key: str | Unset = UNSET,
    lineage_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    order: PostEmployeesByIdMemoryEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfMemory:
    """Enumerate an employee's notes

     The same page as GET /api/v1/employees/{id}/memory, with its filters in the body.

    Args:
        id (str): Employee ID (emp_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        reads (bool | Unset): Filter: reads
        search (str | Unset): Filter: search
        type_ (PostEmployeesByIdMemoryEnumerateType | Unset): Filter: type
        topic (str | Unset): Filter: topic
        topic_contains (str | Unset): Filter: topicContains
        vessel_name (str | Unset): Filter: vesselName
        summary_contains (str | Unset): Filter: summaryContains
        min_salience (float | Unset): Filter: minSalience
        sort_by (PostEmployeesByIdMemoryEnumerateSortBy | Unset): Filter: sortBy
        memory_scope (PostEmployeesByIdMemoryEnumerateMemoryScope | Unset): Filter: memoryScope
        pinned (bool | Unset): Filter: pinned
        key (str | Unset): Filter: key
        lineage_id (str | Unset): Filter: lineageId
        vessel_id (str | Unset): Filter: vesselId
        order (PostEmployeesByIdMemoryEnumerateOrder | Unset): CreatedDescending (default) or
            CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        body (EmployeeMemoryEnumerateRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            reads=reads,
            search=search,
            type_=type_,
            topic=topic,
            topic_contains=topic_contains,
            vessel_name=vessel_name,
            summary_contains=summary_contains,
            min_salience=min_salience,
            sort_by=sort_by,
            memory_scope=memory_scope,
            pinned=pinned,
            key=key,
            lineage_id=lineage_id,
            vessel_id=vessel_id,
            order=order,
            created_after=created_after,
            created_before=created_before,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: EmployeeMemoryEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    reads: bool | Unset = UNSET,
    search: str | Unset = UNSET,
    type_: PostEmployeesByIdMemoryEnumerateType | Unset = UNSET,
    topic: str | Unset = UNSET,
    topic_contains: str | Unset = UNSET,
    vessel_name: str | Unset = UNSET,
    summary_contains: str | Unset = UNSET,
    min_salience: float | Unset = UNSET,
    sort_by: PostEmployeesByIdMemoryEnumerateSortBy | Unset = UNSET,
    memory_scope: PostEmployeesByIdMemoryEnumerateMemoryScope | Unset = UNSET,
    pinned: bool | Unset = UNSET,
    key: str | Unset = UNSET,
    lineage_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    order: PostEmployeesByIdMemoryEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfMemory:
    """Enumerate an employee's notes

     The same page as GET /api/v1/employees/{id}/memory, with its filters in the body.

    Args:
        id (str): Employee ID (emp_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        reads (bool | Unset): Filter: reads
        search (str | Unset): Filter: search
        type_ (PostEmployeesByIdMemoryEnumerateType | Unset): Filter: type
        topic (str | Unset): Filter: topic
        topic_contains (str | Unset): Filter: topicContains
        vessel_name (str | Unset): Filter: vesselName
        summary_contains (str | Unset): Filter: summaryContains
        min_salience (float | Unset): Filter: minSalience
        sort_by (PostEmployeesByIdMemoryEnumerateSortBy | Unset): Filter: sortBy
        memory_scope (PostEmployeesByIdMemoryEnumerateMemoryScope | Unset): Filter: memoryScope
        pinned (bool | Unset): Filter: pinned
        key (str | Unset): Filter: key
        lineage_id (str | Unset): Filter: lineageId
        vessel_id (str | Unset): Filter: vesselId
        order (PostEmployeesByIdMemoryEnumerateOrder | Unset): CreatedDescending (default) or
            CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        body (EmployeeMemoryEnumerateRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            reads=reads,
            search=search,
            type_=type_,
            topic=topic,
            topic_contains=topic_contains,
            vessel_name=vessel_name,
            summary_contains=summary_contains,
            min_salience=min_salience,
            sort_by=sort_by,
            memory_scope=memory_scope,
            pinned=pinned,
            key=key,
            lineage_id=lineage_id,
            vessel_id=vessel_id,
            order=order,
            created_after=created_after,
            created_before=created_before,
        ),
        _parse_response,
    )
