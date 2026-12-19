import datetime
from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_query import EnumerationQuery
from ...models.enumeration_result_of_mission_summary import EnumerationResultOfMissionSummary
from ...models.post_missions_summaries_enumerate_order import PostMissionsSummariesEnumerateOrder
from ...models.post_missions_summaries_enumerate_waiting_gate import PostMissionsSummariesEnumerateWaitingGate
from ...types import UNSET, Unset
from ...wire import utc_text


def _get_kwargs(
    *,
    body: EnumerationQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    tenant_id: str | Unset = UNSET,
    user_id: str | Unset = UNSET,
    order: PostMissionsSummariesEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
    search: str | Unset = UNSET,
    status: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    employee: str | Unset = UNSET,
    parent_mission_id: str | Unset = UNSET,
    roots_only: bool | Unset = UNSET,
    waiting_gate: PostMissionsSummariesEnumerateWaitingGate | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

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

    params["status"] = status

    params["vesselId"] = vessel_id

    params["captainId"] = captain_id

    params["voyageId"] = voyage_id

    params["missionId"] = mission_id

    params["employee"] = employee

    params["parentMissionId"] = parent_mission_id

    params["rootsOnly"] = roots_only

    json_waiting_gate: str | Unset = UNSET
    if not isinstance(waiting_gate, Unset):
        json_waiting_gate = waiting_gate.value

    params["waitingGate"] = json_waiting_gate

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/missions/summaries/enumerate",
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfMissionSummary:
    if response.status_code == 200:
        response_200 = EnumerationResultOfMissionSummary.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    tenant_id: str | Unset = UNSET,
    user_id: str | Unset = UNSET,
    order: PostMissionsSummariesEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
    search: str | Unset = UNSET,
    status: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    employee: str | Unset = UNSET,
    parent_mission_id: str | Unset = UNSET,
    roots_only: bool | Unset = UNSET,
    waiting_gate: PostMissionsSummariesEnumerateWaitingGate | Unset = UNSET,
) -> EnumerationResultOfMissionSummary:
    """Enumerate lightweight mission summaries

     Paginated enumeration of lightweight mission summaries with optional filtering and sorting.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        tenant_id (str | Unset): Tenant filter for a global administrator
        user_id (str | Unset): Owner filter for an administrator
        order (PostMissionsSummariesEnumerateOrder | Unset): CreatedDescending (default) or
            CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        search (str | Unset): Filter: search
        status (str | Unset): Filter: status
        vessel_id (str | Unset): Filter: vesselId
        captain_id (str | Unset): Filter: captainId
        voyage_id (str | Unset): Filter: voyageId
        mission_id (str | Unset): Filter: missionId
        employee (str | Unset): Filter: employee
        parent_mission_id (str | Unset): Filter: parentMissionId
        roots_only (bool | Unset): Filter: rootsOnly
        waiting_gate (PostMissionsSummariesEnumerateWaitingGate | Unset): Filter: waitingGate
        body (EnumerationQuery | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            tenant_id=tenant_id,
            user_id=user_id,
            order=order,
            created_after=created_after,
            created_before=created_before,
            search=search,
            status=status,
            vessel_id=vessel_id,
            captain_id=captain_id,
            voyage_id=voyage_id,
            mission_id=mission_id,
            employee=employee,
            parent_mission_id=parent_mission_id,
            roots_only=roots_only,
            waiting_gate=waiting_gate,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    tenant_id: str | Unset = UNSET,
    user_id: str | Unset = UNSET,
    order: PostMissionsSummariesEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
    search: str | Unset = UNSET,
    status: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    employee: str | Unset = UNSET,
    parent_mission_id: str | Unset = UNSET,
    roots_only: bool | Unset = UNSET,
    waiting_gate: PostMissionsSummariesEnumerateWaitingGate | Unset = UNSET,
) -> EnumerationResultOfMissionSummary:
    """Enumerate lightweight mission summaries

     Paginated enumeration of lightweight mission summaries with optional filtering and sorting.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        tenant_id (str | Unset): Tenant filter for a global administrator
        user_id (str | Unset): Owner filter for an administrator
        order (PostMissionsSummariesEnumerateOrder | Unset): CreatedDescending (default) or
            CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        search (str | Unset): Filter: search
        status (str | Unset): Filter: status
        vessel_id (str | Unset): Filter: vesselId
        captain_id (str | Unset): Filter: captainId
        voyage_id (str | Unset): Filter: voyageId
        mission_id (str | Unset): Filter: missionId
        employee (str | Unset): Filter: employee
        parent_mission_id (str | Unset): Filter: parentMissionId
        roots_only (bool | Unset): Filter: rootsOnly
        waiting_gate (PostMissionsSummariesEnumerateWaitingGate | Unset): Filter: waitingGate
        body (EnumerationQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            tenant_id=tenant_id,
            user_id=user_id,
            order=order,
            created_after=created_after,
            created_before=created_before,
            search=search,
            status=status,
            vessel_id=vessel_id,
            captain_id=captain_id,
            voyage_id=voyage_id,
            mission_id=mission_id,
            employee=employee,
            parent_mission_id=parent_mission_id,
            roots_only=roots_only,
            waiting_gate=waiting_gate,
        ),
        _parse_response,
    )
