import datetime
from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.agent_task_enumerate_request import AgentTaskEnumerateRequest
from ...models.enumeration_result_of_agent_task import EnumerationResultOfAgentTask
from ...models.post_agent_tasks_enumerate_kind import PostAgentTasksEnumerateKind
from ...models.post_agent_tasks_enumerate_order import PostAgentTasksEnumerateOrder
from ...types import UNSET, Unset
from ...wire import utc_text


def _get_kwargs(
    *,
    body: AgentTaskEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    kind: PostAgentTasksEnumerateKind | Unset = UNSET,
    employee_id: str | Unset = UNSET,
    objective_id: str | Unset = UNSET,
    status: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    lineage_id: str | Unset = UNSET,
    order: PostAgentTasksEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    json_kind: str | Unset = UNSET
    if not isinstance(kind, Unset):
        json_kind = kind.value

    params["kind"] = json_kind

    params["employeeId"] = employee_id

    params["objectiveId"] = objective_id

    params["status"] = status

    params["voyageId"] = voyage_id

    params["missionId"] = mission_id

    params["lineageId"] = lineage_id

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
        "url": "/api/v1/agent-tasks/enumerate",
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfAgentTask:
    if response.status_code == 200:
        response_200 = EnumerationResultOfAgentTask.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: AgentTaskEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    kind: PostAgentTasksEnumerateKind | Unset = UNSET,
    employee_id: str | Unset = UNSET,
    objective_id: str | Unset = UNSET,
    status: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    lineage_id: str | Unset = UNSET,
    order: PostAgentTasksEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfAgentTask:
    """Enumerate agent tasks

     One page of tasks, newest first. A task is one request to an employee: a manager's assignment of an
    objective, a voyage, a mission or a question to a direct report. Its states are A2A's: Submitted,
    Working, InputRequired, AuthRequired, Completed, Failed, Canceled, Rejected. An administrator sees
    those of the tenant; anyone else sees the ones they asked for or that run for them. Filters: Status
    (the state), Kind, EmployeeId (given or gave), LineageId, VoyageId, MissionId, ObjectiveId and the
    created-time range. Query string values override the body.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        kind (PostAgentTasksEnumerateKind | Unset): Filter: kind
        employee_id (str | Unset): Filter: employeeId
        objective_id (str | Unset): Filter: objectiveId
        status (str | Unset): Filter: status
        voyage_id (str | Unset): Filter: voyageId
        mission_id (str | Unset): Filter: missionId
        lineage_id (str | Unset): Filter: lineageId
        order (PostAgentTasksEnumerateOrder | Unset): CreatedDescending (default) or
            CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        body (AgentTaskEnumerateRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            kind=kind,
            employee_id=employee_id,
            objective_id=objective_id,
            status=status,
            voyage_id=voyage_id,
            mission_id=mission_id,
            lineage_id=lineage_id,
            order=order,
            created_after=created_after,
            created_before=created_before,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: AgentTaskEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    kind: PostAgentTasksEnumerateKind | Unset = UNSET,
    employee_id: str | Unset = UNSET,
    objective_id: str | Unset = UNSET,
    status: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    lineage_id: str | Unset = UNSET,
    order: PostAgentTasksEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfAgentTask:
    """Enumerate agent tasks

     One page of tasks, newest first. A task is one request to an employee: a manager's assignment of an
    objective, a voyage, a mission or a question to a direct report. Its states are A2A's: Submitted,
    Working, InputRequired, AuthRequired, Completed, Failed, Canceled, Rejected. An administrator sees
    those of the tenant; anyone else sees the ones they asked for or that run for them. Filters: Status
    (the state), Kind, EmployeeId (given or gave), LineageId, VoyageId, MissionId, ObjectiveId and the
    created-time range. Query string values override the body.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        kind (PostAgentTasksEnumerateKind | Unset): Filter: kind
        employee_id (str | Unset): Filter: employeeId
        objective_id (str | Unset): Filter: objectiveId
        status (str | Unset): Filter: status
        voyage_id (str | Unset): Filter: voyageId
        mission_id (str | Unset): Filter: missionId
        lineage_id (str | Unset): Filter: lineageId
        order (PostAgentTasksEnumerateOrder | Unset): CreatedDescending (default) or
            CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        body (AgentTaskEnumerateRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            kind=kind,
            employee_id=employee_id,
            objective_id=objective_id,
            status=status,
            voyage_id=voyage_id,
            mission_id=mission_id,
            lineage_id=lineage_id,
            order=order,
            created_after=created_after,
            created_before=created_before,
        ),
        _parse_response,
    )
