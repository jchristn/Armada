import datetime
from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.agent_act_query import AgentActQuery
from ...models.enumeration_result_of_agent_act import EnumerationResultOfAgentAct
from ...models.post_audit_agents_enumerate_decision import PostAuditAgentsEnumerateDecision
from ...models.post_audit_agents_enumerate_order import PostAuditAgentsEnumerateOrder
from ...models.post_audit_agents_enumerate_result import PostAuditAgentsEnumerateResult
from ...types import UNSET, Unset
from ...wire import utc_text


def _get_kwargs(
    *,
    body: AgentActQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    employee_id: str | Unset = UNSET,
    user_id: str | Unset = UNSET,
    turn_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    lineage_id: str | Unset = UNSET,
    tool: str | Unset = UNSET,
    decision: PostAuditAgentsEnumerateDecision | Unset = UNSET,
    result: PostAuditAgentsEnumerateResult | Unset = UNSET,
    include_reads: bool | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
    order: PostAuditAgentsEnumerateOrder | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["employeeId"] = employee_id

    params["userId"] = user_id

    params["turnId"] = turn_id

    params["missionId"] = mission_id

    params["lineageId"] = lineage_id

    params["tool"] = tool

    json_decision: str | Unset = UNSET
    if not isinstance(decision, Unset):
        json_decision = decision.value

    params["decision"] = json_decision

    json_result: str | Unset = UNSET
    if not isinstance(result, Unset):
        json_result = result.value

    params["result"] = json_result

    params["includeReads"] = include_reads

    json_created_after: str | Unset = UNSET
    if not isinstance(created_after, Unset):
        json_created_after = utc_text(created_after)
    params["createdAfter"] = json_created_after

    json_created_before: str | Unset = UNSET
    if not isinstance(created_before, Unset):
        json_created_before = utc_text(created_before)
    params["createdBefore"] = json_created_before

    json_order: str | Unset = UNSET
    if not isinstance(order, Unset):
        json_order = order.value

    params["order"] = json_order

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/audit/agents/enumerate",
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfAgentAct:
    if response.status_code == 200:
        response_200 = EnumerationResultOfAgentAct.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: AgentActQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    employee_id: str | Unset = UNSET,
    user_id: str | Unset = UNSET,
    turn_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    lineage_id: str | Unset = UNSET,
    tool: str | Unset = UNSET,
    decision: PostAuditAgentsEnumerateDecision | Unset = UNSET,
    result: PostAuditAgentsEnumerateResult | Unset = UNSET,
    include_reads: bool | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
    order: PostAuditAgentsEnumerateOrder | Unset = UNSET,
) -> EnumerationResultOfAgentAct:
    """Enumerate agent acts

     One page of the calls employees and peers made, newest first. Calls that only read are left out
    unless IncludeReads is true. An administrator of the tenant sees the tenant, another person the acts
    done for them, and an employee its own and those of its reports. Filters: EmployeeId, UserId,
    TurnId, MissionId, LineageId, Tool, Decision (Allowed, NeedsApproval, Refused), Result (Started,
    Succeeded, Failed, NotPerformed), CreatedAfter and CreatedBefore. Query string values override the
    body.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        employee_id (str | Unset): Filter: employeeId
        user_id (str | Unset): Owner filter for an administrator
        turn_id (str | Unset): Filter: turnId
        mission_id (str | Unset): Filter: missionId
        lineage_id (str | Unset): Filter: lineageId
        tool (str | Unset): Filter: tool
        decision (PostAuditAgentsEnumerateDecision | Unset): Filter: decision
        result (PostAuditAgentsEnumerateResult | Unset): Filter: result
        include_reads (bool | Unset): Filter: includeReads
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        order (PostAuditAgentsEnumerateOrder | Unset): CreatedDescending (default) or
            CreatedAscending
        body (AgentActQuery | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            employee_id=employee_id,
            user_id=user_id,
            turn_id=turn_id,
            mission_id=mission_id,
            lineage_id=lineage_id,
            tool=tool,
            decision=decision,
            result=result,
            include_reads=include_reads,
            created_after=created_after,
            created_before=created_before,
            order=order,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: AgentActQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    employee_id: str | Unset = UNSET,
    user_id: str | Unset = UNSET,
    turn_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    lineage_id: str | Unset = UNSET,
    tool: str | Unset = UNSET,
    decision: PostAuditAgentsEnumerateDecision | Unset = UNSET,
    result: PostAuditAgentsEnumerateResult | Unset = UNSET,
    include_reads: bool | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
    order: PostAuditAgentsEnumerateOrder | Unset = UNSET,
) -> EnumerationResultOfAgentAct:
    """Enumerate agent acts

     One page of the calls employees and peers made, newest first. Calls that only read are left out
    unless IncludeReads is true. An administrator of the tenant sees the tenant, another person the acts
    done for them, and an employee its own and those of its reports. Filters: EmployeeId, UserId,
    TurnId, MissionId, LineageId, Tool, Decision (Allowed, NeedsApproval, Refused), Result (Started,
    Succeeded, Failed, NotPerformed), CreatedAfter and CreatedBefore. Query string values override the
    body.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        employee_id (str | Unset): Filter: employeeId
        user_id (str | Unset): Owner filter for an administrator
        turn_id (str | Unset): Filter: turnId
        mission_id (str | Unset): Filter: missionId
        lineage_id (str | Unset): Filter: lineageId
        tool (str | Unset): Filter: tool
        decision (PostAuditAgentsEnumerateDecision | Unset): Filter: decision
        result (PostAuditAgentsEnumerateResult | Unset): Filter: result
        include_reads (bool | Unset): Filter: includeReads
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        order (PostAuditAgentsEnumerateOrder | Unset): CreatedDescending (default) or
            CreatedAscending
        body (AgentActQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            employee_id=employee_id,
            user_id=user_id,
            turn_id=turn_id,
            mission_id=mission_id,
            lineage_id=lineage_id,
            tool=tool,
            decision=decision,
            result=result,
            include_reads=include_reads,
            created_after=created_after,
            created_before=created_before,
            order=order,
        ),
        _parse_response,
    )
