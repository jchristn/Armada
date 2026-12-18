import datetime
from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_memory import EnumerationResultOfMemory
from ...models.get_employees_by_id_memory_order import GetEmployeesByIdMemoryOrder
from ...models.get_employees_by_id_memory_sort_by import GetEmployeesByIdMemorySortBy
from ...types import UNSET, Unset
from ...wire import utc_text


def _get_kwargs(
    id: str,
    *,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    reads: bool | Unset = UNSET,
    memory_scope: str | Unset = UNSET,
    pinned: bool | Unset = UNSET,
    key: str | Unset = UNSET,
    lineage_id: str | Unset = UNSET,
    search: str | Unset = UNSET,
    type_: str | Unset = UNSET,
    topic: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    topic_contains: str | Unset = UNSET,
    vessel_name: str | Unset = UNSET,
    summary_contains: str | Unset = UNSET,
    min_salience: float | Unset = UNSET,
    sort_by: GetEmployeesByIdMemorySortBy | Unset = UNSET,
    order: GetEmployeesByIdMemoryOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["reads"] = reads

    params["memoryScope"] = memory_scope

    params["pinned"] = pinned

    params["key"] = key

    params["lineageId"] = lineage_id

    params["search"] = search

    params["type"] = type_

    params["topic"] = topic

    params["vesselId"] = vessel_id

    params["topicContains"] = topic_contains

    params["vesselName"] = vessel_name

    params["summaryContains"] = summary_contains

    params["minSalience"] = min_salience

    json_sort_by: str | Unset = UNSET
    if not isinstance(sort_by, Unset):
        json_sort_by = sort_by.value

    params["sortBy"] = json_sort_by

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
        "method": "get",
        "url": "/api/v1/employees/{id}/memory".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
    }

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
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    reads: bool | Unset = UNSET,
    memory_scope: str | Unset = UNSET,
    pinned: bool | Unset = UNSET,
    key: str | Unset = UNSET,
    lineage_id: str | Unset = UNSET,
    search: str | Unset = UNSET,
    type_: str | Unset = UNSET,
    topic: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    topic_contains: str | Unset = UNSET,
    vessel_name: str | Unset = UNSET,
    summary_contains: str | Unset = UNSET,
    min_salience: float | Unset = UNSET,
    sort_by: GetEmployeesByIdMemorySortBy | Unset = UNSET,
    order: GetEmployeesByIdMemoryOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfMemory:
    """List an employee's notes

     One page of the notes that belong to the employee: its own (memoryScope Employee), the team notes it
    wrote as a manager (Team) and the organization notes it wrote as the root (Organization). With
    reads=true also what its runs read: the notes of everyone below it, its managers' team notes and its
    organization's notes. Ordered by salience, then newest. Filters: memoryScope, pinned, key,
    lineageId, search, type, topic, topicContains, summaryContains, minSalience, vesselId and the
    created-time range.

    Args:
        id (str): Employee ID (emp_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        reads (bool | Unset): true to add what the employee's runs read
        memory_scope (str | Unset): Employee, Team or Organization
        pinned (bool | Unset): true for pinned notes only, false for unpinned only
        key (str | Unset): Exact stable key, for example lesson/build/vsl_x/rework
        lineage_id (str | Unset): Only notes written in this lineage
        search (str | Unset): Case-insensitive text matched against content, topic, and tags
        type_ (str | Unset): Memory type (Episodic, Semantic, Procedural)
        topic (str | Unset): Exact topic (case-insensitive)
        vessel_id (str | Unset): Filter by vessel or source vessel ID
        topic_contains (str | Unset): Filter: topicContains
        vessel_name (str | Unset): Filter: vesselName
        summary_contains (str | Unset): Filter: summaryContains
        min_salience (float | Unset): Filter: minSalience
        sort_by (GetEmployeesByIdMemorySortBy | Unset): Filter: sortBy
        order (GetEmployeesByIdMemoryOrder | Unset): CreatedDescending (default) or
            CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)

    """

    return client.call(
        _get_kwargs(
            id=id,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            reads=reads,
            memory_scope=memory_scope,
            pinned=pinned,
            key=key,
            lineage_id=lineage_id,
            search=search,
            type_=type_,
            topic=topic,
            vessel_id=vessel_id,
            topic_contains=topic_contains,
            vessel_name=vessel_name,
            summary_contains=summary_contains,
            min_salience=min_salience,
            sort_by=sort_by,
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
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    reads: bool | Unset = UNSET,
    memory_scope: str | Unset = UNSET,
    pinned: bool | Unset = UNSET,
    key: str | Unset = UNSET,
    lineage_id: str | Unset = UNSET,
    search: str | Unset = UNSET,
    type_: str | Unset = UNSET,
    topic: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    topic_contains: str | Unset = UNSET,
    vessel_name: str | Unset = UNSET,
    summary_contains: str | Unset = UNSET,
    min_salience: float | Unset = UNSET,
    sort_by: GetEmployeesByIdMemorySortBy | Unset = UNSET,
    order: GetEmployeesByIdMemoryOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfMemory:
    """List an employee's notes

     One page of the notes that belong to the employee: its own (memoryScope Employee), the team notes it
    wrote as a manager (Team) and the organization notes it wrote as the root (Organization). With
    reads=true also what its runs read: the notes of everyone below it, its managers' team notes and its
    organization's notes. Ordered by salience, then newest. Filters: memoryScope, pinned, key,
    lineageId, search, type, topic, topicContains, summaryContains, minSalience, vesselId and the
    created-time range.

    Args:
        id (str): Employee ID (emp_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        reads (bool | Unset): true to add what the employee's runs read
        memory_scope (str | Unset): Employee, Team or Organization
        pinned (bool | Unset): true for pinned notes only, false for unpinned only
        key (str | Unset): Exact stable key, for example lesson/build/vsl_x/rework
        lineage_id (str | Unset): Only notes written in this lineage
        search (str | Unset): Case-insensitive text matched against content, topic, and tags
        type_ (str | Unset): Memory type (Episodic, Semantic, Procedural)
        topic (str | Unset): Exact topic (case-insensitive)
        vessel_id (str | Unset): Filter by vessel or source vessel ID
        topic_contains (str | Unset): Filter: topicContains
        vessel_name (str | Unset): Filter: vesselName
        summary_contains (str | Unset): Filter: summaryContains
        min_salience (float | Unset): Filter: minSalience
        sort_by (GetEmployeesByIdMemorySortBy | Unset): Filter: sortBy
        order (GetEmployeesByIdMemoryOrder | Unset): CreatedDescending (default) or
            CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            reads=reads,
            memory_scope=memory_scope,
            pinned=pinned,
            key=key,
            lineage_id=lineage_id,
            search=search,
            type_=type_,
            topic=topic,
            vessel_id=vessel_id,
            topic_contains=topic_contains,
            vessel_name=vessel_name,
            summary_contains=summary_contains,
            min_salience=min_salience,
            sort_by=sort_by,
            order=order,
            created_after=created_after,
            created_before=created_before,
        ),
        _parse_response,
    )
