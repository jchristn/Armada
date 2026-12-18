from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_memory import EnumerationResultOfMemory
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    order: str | Unset = UNSET,
    sort_by: str | Unset = UNSET,
    created_after: str | Unset = UNSET,
    created_before: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    search: str | Unset = UNSET,
    type_: str | Unset = UNSET,
    topic: str | Unset = UNSET,
    topic_contains: str | Unset = UNSET,
    vessel_name: str | Unset = UNSET,
    summary_contains: str | Unset = UNSET,
    scope: str | Unset = UNSET,
    min_salience: float | Unset = UNSET,
    key: str | Unset = UNSET,
    tenant_id: str | Unset = UNSET,
    user_id: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["order"] = order

    params["sortBy"] = sort_by

    params["createdAfter"] = created_after

    params["createdBefore"] = created_before

    params["vesselId"] = vessel_id

    params["voyageId"] = voyage_id

    params["missionId"] = mission_id

    params["search"] = search

    params["type"] = type_

    params["topic"] = topic

    params["topicContains"] = topic_contains

    params["vesselName"] = vessel_name

    params["summaryContains"] = summary_contains

    params["scope"] = scope

    params["minSalience"] = min_salience

    params["key"] = key

    params["tenantId"] = tenant_id

    params["userId"] = user_id

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/memories",
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfMemory:
    if response.status_code == 200:
        response_200 = EnumerationResultOfMemory.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    order: str | Unset = UNSET,
    sort_by: str | Unset = UNSET,
    created_after: str | Unset = UNSET,
    created_before: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    search: str | Unset = UNSET,
    type_: str | Unset = UNSET,
    topic: str | Unset = UNSET,
    topic_contains: str | Unset = UNSET,
    vessel_name: str | Unset = UNSET,
    summary_contains: str | Unset = UNSET,
    scope: str | Unset = UNSET,
    min_salience: float | Unset = UNSET,
    key: str | Unset = UNSET,
    tenant_id: str | Unset = UNSET,
    user_id: str | Unset = UNSET,
) -> EnumerationResultOfMemory:
    """List/search memories

     Returns durable memories visible to the caller. Accepts the standard enumeration query parameters
    (maxResults, skip, continuationToken, order, createdAfter, createdBefore, vesselId, voyageId,
    missionId, tenantId, userId) plus search, type, topic, topicContains, vesselName, summaryContains,
    scope, minSalience, and sortBy. Without sortBy or order, results are ordered by salience, then
    newest first.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        order (str | Unset): CreatedAscending or CreatedDescending; the direction of sortBy
        sort_by (str | Unset): Created, Updated, Salience, Vessel, Type, Topic, Summary, or
            Visibility
        created_after (str | Unset): Only memories created after this timestamp
        created_before (str | Unset): Only memories created before this timestamp
        vessel_id (str | Unset): Filter by vessel or source vessel ID
        voyage_id (str | Unset): Filter by source voyage ID
        mission_id (str | Unset): Filter by source mission ID
        search (str | Unset): Case-insensitive text matched against content, topic, and tags
        type_ (str | Unset): Memory type (Episodic, Semantic, Procedural)
        topic (str | Unset): Exact topic (case-insensitive)
        topic_contains (str | Unset): Topic substring (case-insensitive)
        vessel_name (str | Unset): Vessel name substring (case-insensitive)
        summary_contains (str | Unset): Summary (or content) substring (case-insensitive)
        scope (str | Unset): Visibility (TenantWide or UserSpecific)
        min_salience (float | Unset): Minimum salience (0.0-1.0)
        key (str | Unset): Exact stable key
        tenant_id (str | Unset): Tenant filter for a global administrator
        user_id (str | Unset): Owner filter for an administrator

    """

    return client.call(
        _get_kwargs(
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            order=order,
            sort_by=sort_by,
            created_after=created_after,
            created_before=created_before,
            vessel_id=vessel_id,
            voyage_id=voyage_id,
            mission_id=mission_id,
            search=search,
            type_=type_,
            topic=topic,
            topic_contains=topic_contains,
            vessel_name=vessel_name,
            summary_contains=summary_contains,
            scope=scope,
            min_salience=min_salience,
            key=key,
            tenant_id=tenant_id,
            user_id=user_id,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    order: str | Unset = UNSET,
    sort_by: str | Unset = UNSET,
    created_after: str | Unset = UNSET,
    created_before: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    search: str | Unset = UNSET,
    type_: str | Unset = UNSET,
    topic: str | Unset = UNSET,
    topic_contains: str | Unset = UNSET,
    vessel_name: str | Unset = UNSET,
    summary_contains: str | Unset = UNSET,
    scope: str | Unset = UNSET,
    min_salience: float | Unset = UNSET,
    key: str | Unset = UNSET,
    tenant_id: str | Unset = UNSET,
    user_id: str | Unset = UNSET,
) -> EnumerationResultOfMemory:
    """List/search memories

     Returns durable memories visible to the caller. Accepts the standard enumeration query parameters
    (maxResults, skip, continuationToken, order, createdAfter, createdBefore, vesselId, voyageId,
    missionId, tenantId, userId) plus search, type, topic, topicContains, vesselName, summaryContains,
    scope, minSalience, and sortBy. Without sortBy or order, results are ordered by salience, then
    newest first.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        order (str | Unset): CreatedAscending or CreatedDescending; the direction of sortBy
        sort_by (str | Unset): Created, Updated, Salience, Vessel, Type, Topic, Summary, or
            Visibility
        created_after (str | Unset): Only memories created after this timestamp
        created_before (str | Unset): Only memories created before this timestamp
        vessel_id (str | Unset): Filter by vessel or source vessel ID
        voyage_id (str | Unset): Filter by source voyage ID
        mission_id (str | Unset): Filter by source mission ID
        search (str | Unset): Case-insensitive text matched against content, topic, and tags
        type_ (str | Unset): Memory type (Episodic, Semantic, Procedural)
        topic (str | Unset): Exact topic (case-insensitive)
        topic_contains (str | Unset): Topic substring (case-insensitive)
        vessel_name (str | Unset): Vessel name substring (case-insensitive)
        summary_contains (str | Unset): Summary (or content) substring (case-insensitive)
        scope (str | Unset): Visibility (TenantWide or UserSpecific)
        min_salience (float | Unset): Minimum salience (0.0-1.0)
        key (str | Unset): Exact stable key
        tenant_id (str | Unset): Tenant filter for a global administrator
        user_id (str | Unset): Owner filter for an administrator

    """

    return await client.call_async(
        _get_kwargs(
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            order=order,
            sort_by=sort_by,
            created_after=created_after,
            created_before=created_before,
            vessel_id=vessel_id,
            voyage_id=voyage_id,
            mission_id=mission_id,
            search=search,
            type_=type_,
            topic=topic,
            topic_contains=topic_contains,
            vessel_name=vessel_name,
            summary_contains=summary_contains,
            scope=scope,
            min_salience=min_salience,
            key=key,
            tenant_id=tenant_id,
            user_id=user_id,
        ),
        _parse_response,
    )
