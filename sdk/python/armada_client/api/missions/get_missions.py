import datetime
from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_mission import EnumerationResultOfMission
from ...models.get_missions_order import GetMissionsOrder
from ...models.get_missions_waiting_gate import GetMissionsWaitingGate
from ...types import UNSET, Unset
from ...wire import utc_text


def _get_kwargs(
    *,
    status: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    employee: str | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    tenant_id: str | Unset = UNSET,
    user_id: str | Unset = UNSET,
    order: GetMissionsOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
    search: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    parent_mission_id: str | Unset = UNSET,
    roots_only: bool | Unset = UNSET,
    waiting_gate: GetMissionsWaitingGate | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["status"] = status

    params["vesselId"] = vessel_id

    params["captainId"] = captain_id

    params["voyageId"] = voyage_id

    params["employee"] = employee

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

    params["missionId"] = mission_id

    params["parentMissionId"] = parent_mission_id

    params["rootsOnly"] = roots_only

    json_waiting_gate: str | Unset = UNSET
    if not isinstance(waiting_gate, Unset):
        json_waiting_gate = waiting_gate.value

    params["waitingGate"] = json_waiting_gate

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/missions",
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfMission:
    if response.status_code == 200:
        response_200 = EnumerationResultOfMission.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    status: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    employee: str | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    tenant_id: str | Unset = UNSET,
    user_id: str | Unset = UNSET,
    order: GetMissionsOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
    search: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    parent_mission_id: str | Unset = UNSET,
    roots_only: bool | Unset = UNSET,
    waiting_gate: GetMissionsWaitingGate | Unset = UNSET,
) -> EnumerationResultOfMission:
    """List all missions

     Returns all missions, filterable by status, vesselId, captainId, voyageId, or employee.

    Args:
        status (str | Unset): Filter by mission status (Pending, Assigned, InProgress,
            WorkProduced, Testing, Review, Complete, Failed, LandingFailed, Cancelled)
        vessel_id (str | Unset): Filter by vessel ID
        captain_id (str | Unset): Filter by captain ID
        voyage_id (str | Unset): Filter by voyage ID
        employee (str | Unset): Filter by the employee that does the work, an employee ID or name
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        tenant_id (str | Unset): Tenant filter for a global administrator
        user_id (str | Unset): Owner filter for an administrator
        order (GetMissionsOrder | Unset): CreatedDescending (default) or CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        search (str | Unset): Filter: search
        mission_id (str | Unset): Filter: missionId
        parent_mission_id (str | Unset): Filter: parentMissionId
        roots_only (bool | Unset): Filter: rootsOnly
        waiting_gate (GetMissionsWaitingGate | Unset): Filter: waitingGate

    """

    return client.call(
        _get_kwargs(
            status=status,
            vessel_id=vessel_id,
            captain_id=captain_id,
            voyage_id=voyage_id,
            employee=employee,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            tenant_id=tenant_id,
            user_id=user_id,
            order=order,
            created_after=created_after,
            created_before=created_before,
            search=search,
            mission_id=mission_id,
            parent_mission_id=parent_mission_id,
            roots_only=roots_only,
            waiting_gate=waiting_gate,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    status: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    employee: str | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    tenant_id: str | Unset = UNSET,
    user_id: str | Unset = UNSET,
    order: GetMissionsOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
    search: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    parent_mission_id: str | Unset = UNSET,
    roots_only: bool | Unset = UNSET,
    waiting_gate: GetMissionsWaitingGate | Unset = UNSET,
) -> EnumerationResultOfMission:
    """List all missions

     Returns all missions, filterable by status, vesselId, captainId, voyageId, or employee.

    Args:
        status (str | Unset): Filter by mission status (Pending, Assigned, InProgress,
            WorkProduced, Testing, Review, Complete, Failed, LandingFailed, Cancelled)
        vessel_id (str | Unset): Filter by vessel ID
        captain_id (str | Unset): Filter by captain ID
        voyage_id (str | Unset): Filter by voyage ID
        employee (str | Unset): Filter by the employee that does the work, an employee ID or name
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        tenant_id (str | Unset): Tenant filter for a global administrator
        user_id (str | Unset): Owner filter for an administrator
        order (GetMissionsOrder | Unset): CreatedDescending (default) or CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        search (str | Unset): Filter: search
        mission_id (str | Unset): Filter: missionId
        parent_mission_id (str | Unset): Filter: parentMissionId
        roots_only (bool | Unset): Filter: rootsOnly
        waiting_gate (GetMissionsWaitingGate | Unset): Filter: waitingGate

    """

    return await client.call_async(
        _get_kwargs(
            status=status,
            vessel_id=vessel_id,
            captain_id=captain_id,
            voyage_id=voyage_id,
            employee=employee,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            tenant_id=tenant_id,
            user_id=user_id,
            order=order,
            created_after=created_after,
            created_before=created_before,
            search=search,
            mission_id=mission_id,
            parent_mission_id=parent_mission_id,
            roots_only=roots_only,
            waiting_gate=waiting_gate,
        ),
        _parse_response,
    )
