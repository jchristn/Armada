import datetime
from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_armada_event import EnumerationResultOfArmadaEvent
from ...models.get_events_order import GetEventsOrder
from ...types import UNSET, Unset
from ...wire import utc_text


def _get_kwargs(
    *,
    type_: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    limit: int | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    tenant_id: str | Unset = UNSET,
    user_id: str | Unset = UNSET,
    order: GetEventsOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
    search: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["type"] = type_

    params["captainId"] = captain_id

    params["missionId"] = mission_id

    params["vesselId"] = vessel_id

    params["voyageId"] = voyage_id

    params["limit"] = limit

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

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

    params["search"] = search

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/events",
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfArmadaEvent:
    if response.status_code == 200:
        response_200 = EnumerationResultOfArmadaEvent.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    type_: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    limit: int | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    tenant_id: str | Unset = UNSET,
    user_id: str | Unset = UNSET,
    order: GetEventsOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
    search: str | Unset = UNSET,
) -> EnumerationResultOfArmadaEvent:
    """List events

     Returns system events, filterable by type, captainId, missionId, vesselId, or voyageId. Default
    limit is 50.

    Args:
        type_ (str | Unset): Filter by event type (e.g. mission.status_changed, captain.launched)
        captain_id (str | Unset): Filter by captain ID
        mission_id (str | Unset): Filter by mission ID
        vessel_id (str | Unset): Filter by vessel ID
        voyage_id (str | Unset): Filter by voyage ID
        limit (int | Unset): Maximum number of events to return (default: 50)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        tenant_id (str | Unset): Tenant filter for a global administrator
        user_id (str | Unset): Owner filter for an administrator
        order (GetEventsOrder | Unset): CreatedDescending (default) or CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        search (str | Unset): Filter: search

    """

    return client.call(
        _get_kwargs(
            type_=type_,
            captain_id=captain_id,
            mission_id=mission_id,
            vessel_id=vessel_id,
            voyage_id=voyage_id,
            limit=limit,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            tenant_id=tenant_id,
            user_id=user_id,
            order=order,
            created_after=created_after,
            created_before=created_before,
            search=search,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    type_: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    limit: int | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    tenant_id: str | Unset = UNSET,
    user_id: str | Unset = UNSET,
    order: GetEventsOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
    search: str | Unset = UNSET,
) -> EnumerationResultOfArmadaEvent:
    """List events

     Returns system events, filterable by type, captainId, missionId, vesselId, or voyageId. Default
    limit is 50.

    Args:
        type_ (str | Unset): Filter by event type (e.g. mission.status_changed, captain.launched)
        captain_id (str | Unset): Filter by captain ID
        mission_id (str | Unset): Filter by mission ID
        vessel_id (str | Unset): Filter by vessel ID
        voyage_id (str | Unset): Filter by voyage ID
        limit (int | Unset): Maximum number of events to return (default: 50)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        tenant_id (str | Unset): Tenant filter for a global administrator
        user_id (str | Unset): Owner filter for an administrator
        order (GetEventsOrder | Unset): CreatedDescending (default) or CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        search (str | Unset): Filter: search

    """

    return await client.call_async(
        _get_kwargs(
            type_=type_,
            captain_id=captain_id,
            mission_id=mission_id,
            vessel_id=vessel_id,
            voyage_id=voyage_id,
            limit=limit,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            tenant_id=tenant_id,
            user_id=user_id,
            order=order,
            created_after=created_after,
            created_before=created_before,
            search=search,
        ),
        _parse_response,
    )
