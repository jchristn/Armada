import datetime
from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_escalation import EnumerationResultOfEscalation
from ...models.escalation_enumerate_request import EscalationEnumerateRequest
from ...models.post_escalations_enumerate_level import PostEscalationsEnumerateLevel
from ...models.post_escalations_enumerate_order import PostEscalationsEnumerateOrder
from ...types import UNSET, Unset
from ...wire import utc_text


def _get_kwargs(
    *,
    body: EscalationEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    level: PostEscalationsEnumerateLevel | Unset = UNSET,
    employee_id: str | Unset = UNSET,
    lineage_id: str | Unset = UNSET,
    status: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    order: PostEscalationsEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    json_level: str | Unset = UNSET
    if not isinstance(level, Unset):
        json_level = level.value

    params["level"] = json_level

    params["employeeId"] = employee_id

    params["lineageId"] = lineage_id

    params["status"] = status

    params["voyageId"] = voyage_id

    params["missionId"] = mission_id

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
        "url": "/api/v1/escalations/enumerate",
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfEscalation:
    if response.status_code == 200:
        response_200 = EnumerationResultOfEscalation.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: EscalationEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    level: PostEscalationsEnumerateLevel | Unset = UNSET,
    employee_id: str | Unset = UNSET,
    lineage_id: str | Unset = UNSET,
    status: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    order: PostEscalationsEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfEscalation:
    """Enumerate escalations

     One page of questions employees could not settle, newest first. One goes to the manager above its
    employee, which answers it or passes it up, until a person has it (Level Person). Status is Open,
    Answered or Cancelled. An administrator sees those of the tenant; anyone else sees the ones their
    work raised and those of the executives they own or belong to. Filters: Status, Level, EmployeeId
    (raised, holds or answered), LineageId, VoyageId, MissionId and the created-time range. Query string
    values override the body.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        level (PostEscalationsEnumerateLevel | Unset): Filter: level
        employee_id (str | Unset): Filter: employeeId
        lineage_id (str | Unset): Filter: lineageId
        status (str | Unset): Filter: status
        voyage_id (str | Unset): Filter: voyageId
        mission_id (str | Unset): Filter: missionId
        order (PostEscalationsEnumerateOrder | Unset): CreatedDescending (default) or
            CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        body (EscalationEnumerateRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            level=level,
            employee_id=employee_id,
            lineage_id=lineage_id,
            status=status,
            voyage_id=voyage_id,
            mission_id=mission_id,
            order=order,
            created_after=created_after,
            created_before=created_before,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: EscalationEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    level: PostEscalationsEnumerateLevel | Unset = UNSET,
    employee_id: str | Unset = UNSET,
    lineage_id: str | Unset = UNSET,
    status: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    order: PostEscalationsEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfEscalation:
    """Enumerate escalations

     One page of questions employees could not settle, newest first. One goes to the manager above its
    employee, which answers it or passes it up, until a person has it (Level Person). Status is Open,
    Answered or Cancelled. An administrator sees those of the tenant; anyone else sees the ones their
    work raised and those of the executives they own or belong to. Filters: Status, Level, EmployeeId
    (raised, holds or answered), LineageId, VoyageId, MissionId and the created-time range. Query string
    values override the body.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        level (PostEscalationsEnumerateLevel | Unset): Filter: level
        employee_id (str | Unset): Filter: employeeId
        lineage_id (str | Unset): Filter: lineageId
        status (str | Unset): Filter: status
        voyage_id (str | Unset): Filter: voyageId
        mission_id (str | Unset): Filter: missionId
        order (PostEscalationsEnumerateOrder | Unset): CreatedDescending (default) or
            CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        body (EscalationEnumerateRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            level=level,
            employee_id=employee_id,
            lineage_id=lineage_id,
            status=status,
            voyage_id=voyage_id,
            mission_id=mission_id,
            order=order,
            created_after=created_after,
            created_before=created_before,
        ),
        _parse_response,
    )
