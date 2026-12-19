import datetime
from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_memory import EnumerationResultOfMemory
from ...models.memory_enumerate_request import MemoryEnumerateRequest
from ...models.post_memories_enumerate_order import PostMemoriesEnumerateOrder
from ...models.post_memories_enumerate_scope import PostMemoriesEnumerateScope
from ...models.post_memories_enumerate_sort_by import PostMemoriesEnumerateSortBy
from ...models.post_memories_enumerate_type import PostMemoriesEnumerateType
from ...types import UNSET, Unset
from ...wire import utc_text


def _get_kwargs(
    *,
    body: MemoryEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    type_: PostMemoriesEnumerateType | Unset = UNSET,
    topic: str | Unset = UNSET,
    topic_contains: str | Unset = UNSET,
    vessel_name: str | Unset = UNSET,
    summary_contains: str | Unset = UNSET,
    scope: PostMemoriesEnumerateScope | Unset = UNSET,
    min_salience: float | Unset = UNSET,
    sort_by: PostMemoriesEnumerateSortBy | Unset = UNSET,
    key: str | Unset = UNSET,
    search: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    tenant_id: str | Unset = UNSET,
    user_id: str | Unset = UNSET,
    order: PostMemoriesEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    json_type_: str | Unset = UNSET
    if not isinstance(type_, Unset):
        json_type_ = type_.value

    params["type"] = json_type_

    params["topic"] = topic

    params["topicContains"] = topic_contains

    params["vesselName"] = vessel_name

    params["summaryContains"] = summary_contains

    json_scope: str | Unset = UNSET
    if not isinstance(scope, Unset):
        json_scope = scope.value

    params["scope"] = json_scope

    params["minSalience"] = min_salience

    json_sort_by: str | Unset = UNSET
    if not isinstance(sort_by, Unset):
        json_sort_by = sort_by.value

    params["sortBy"] = json_sort_by

    params["key"] = key

    params["search"] = search

    params["vesselId"] = vessel_id

    params["voyageId"] = voyage_id

    params["missionId"] = mission_id

    params["tenantId"] = tenant_id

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
        "url": "/api/v1/memories/enumerate",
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
    *,
    client: ArmadaClient,
    body: MemoryEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    type_: PostMemoriesEnumerateType | Unset = UNSET,
    topic: str | Unset = UNSET,
    topic_contains: str | Unset = UNSET,
    vessel_name: str | Unset = UNSET,
    summary_contains: str | Unset = UNSET,
    scope: PostMemoriesEnumerateScope | Unset = UNSET,
    min_salience: float | Unset = UNSET,
    sort_by: PostMemoriesEnumerateSortBy | Unset = UNSET,
    key: str | Unset = UNSET,
    search: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    tenant_id: str | Unset = UNSET,
    user_id: str | Unset = UNSET,
    order: PostMemoriesEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfMemory:
    """Enumerate memories

     Paginated enumeration of the memories visible to the caller with filtering and sorting. Accepts
    every EnumerationQuery field plus search, type, topic, topicContains, vesselName, summaryContains,
    scope, minSalience, and sortBy. Order is the sort direction. Without sortBy or order, results are
    ordered by salience, then newest first.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        type_ (PostMemoriesEnumerateType | Unset): Filter: type
        topic (str | Unset): Filter: topic
        topic_contains (str | Unset): Filter: topicContains
        vessel_name (str | Unset): Filter: vesselName
        summary_contains (str | Unset): Filter: summaryContains
        scope (PostMemoriesEnumerateScope | Unset): Filter: scope
        min_salience (float | Unset): Filter: minSalience
        sort_by (PostMemoriesEnumerateSortBy | Unset): Filter: sortBy
        key (str | Unset): Filter: key
        search (str | Unset): Filter: search
        vessel_id (str | Unset): Filter: vesselId
        voyage_id (str | Unset): Filter: voyageId
        mission_id (str | Unset): Filter: missionId
        tenant_id (str | Unset): Tenant filter for a global administrator
        user_id (str | Unset): Owner filter for an administrator
        order (PostMemoriesEnumerateOrder | Unset): CreatedDescending (default) or
            CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        body (MemoryEnumerateRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            type_=type_,
            topic=topic,
            topic_contains=topic_contains,
            vessel_name=vessel_name,
            summary_contains=summary_contains,
            scope=scope,
            min_salience=min_salience,
            sort_by=sort_by,
            key=key,
            search=search,
            vessel_id=vessel_id,
            voyage_id=voyage_id,
            mission_id=mission_id,
            tenant_id=tenant_id,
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
    body: MemoryEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    type_: PostMemoriesEnumerateType | Unset = UNSET,
    topic: str | Unset = UNSET,
    topic_contains: str | Unset = UNSET,
    vessel_name: str | Unset = UNSET,
    summary_contains: str | Unset = UNSET,
    scope: PostMemoriesEnumerateScope | Unset = UNSET,
    min_salience: float | Unset = UNSET,
    sort_by: PostMemoriesEnumerateSortBy | Unset = UNSET,
    key: str | Unset = UNSET,
    search: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    tenant_id: str | Unset = UNSET,
    user_id: str | Unset = UNSET,
    order: PostMemoriesEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfMemory:
    """Enumerate memories

     Paginated enumeration of the memories visible to the caller with filtering and sorting. Accepts
    every EnumerationQuery field plus search, type, topic, topicContains, vesselName, summaryContains,
    scope, minSalience, and sortBy. Order is the sort direction. Without sortBy or order, results are
    ordered by salience, then newest first.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        type_ (PostMemoriesEnumerateType | Unset): Filter: type
        topic (str | Unset): Filter: topic
        topic_contains (str | Unset): Filter: topicContains
        vessel_name (str | Unset): Filter: vesselName
        summary_contains (str | Unset): Filter: summaryContains
        scope (PostMemoriesEnumerateScope | Unset): Filter: scope
        min_salience (float | Unset): Filter: minSalience
        sort_by (PostMemoriesEnumerateSortBy | Unset): Filter: sortBy
        key (str | Unset): Filter: key
        search (str | Unset): Filter: search
        vessel_id (str | Unset): Filter: vesselId
        voyage_id (str | Unset): Filter: voyageId
        mission_id (str | Unset): Filter: missionId
        tenant_id (str | Unset): Tenant filter for a global administrator
        user_id (str | Unset): Owner filter for an administrator
        order (PostMemoriesEnumerateOrder | Unset): CreatedDescending (default) or
            CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        body (MemoryEnumerateRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            type_=type_,
            topic=topic,
            topic_contains=topic_contains,
            vessel_name=vessel_name,
            summary_contains=summary_contains,
            scope=scope,
            min_salience=min_salience,
            sort_by=sort_by,
            key=key,
            search=search,
            vessel_id=vessel_id,
            voyage_id=voyage_id,
            mission_id=mission_id,
            tenant_id=tenant_id,
            user_id=user_id,
            order=order,
            created_after=created_after,
            created_before=created_before,
        ),
        _parse_response,
    )
