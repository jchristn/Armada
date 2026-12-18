from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    employee_id: str | Unset = UNSET,
    user_id: str | Unset = UNSET,
    turn_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    lineage_id: str | Unset = UNSET,
    tool: str | Unset = UNSET,
    decision: str | Unset = UNSET,
    result: str | Unset = UNSET,
    include_reads: str | Unset = UNSET,
    created_after: str | Unset = UNSET,
    created_before: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["employeeId"] = employee_id

    params["userId"] = user_id

    params["turnId"] = turn_id

    params["missionId"] = mission_id

    params["lineageId"] = lineage_id

    params["tool"] = tool

    params["decision"] = decision

    params["result"] = result

    params["includeReads"] = include_reads

    params["createdAfter"] = created_after

    params["createdBefore"] = created_before

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/audit/agents/export",
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> str:
    if response.status_code == 200:
        response_200 = response.text
        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    employee_id: str | Unset = UNSET,
    user_id: str | Unset = UNSET,
    turn_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    lineage_id: str | Unset = UNSET,
    tool: str | Unset = UNSET,
    decision: str | Unset = UNSET,
    result: str | Unset = UNSET,
    include_reads: str | Unset = UNSET,
    created_after: str | Unset = UNSET,
    created_before: str | Unset = UNSET,
) -> str:
    """Export agent acts

     The acts the same filters select, as CSV with a header row, oldest first. At most 50000 acts fit in
    one export: a filter that selects more answers 400, so narrow the time range and export in parts.

    Args:
        employee_id (str | Unset): Acts of this employee
        user_id (str | Unset): Acts done for this person
        turn_id (str | Unset): Acts of this turn
        mission_id (str | Unset): Acts of this mission's runs
        lineage_id (str | Unset): Acts of this lineage
        tool (str | Unset): Calls of this tool
        decision (str | Unset): Allowed, NeedsApproval or Refused
        result (str | Unset): Started, Succeeded, Failed or NotPerformed
        include_reads (str | Unset): Whether calls that only read are included (default false)
        created_after (str | Unset): Calls after this time (UTC)
        created_before (str | Unset): Calls before this time (UTC)

    """

    return client.call(
        _get_kwargs(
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
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    employee_id: str | Unset = UNSET,
    user_id: str | Unset = UNSET,
    turn_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    lineage_id: str | Unset = UNSET,
    tool: str | Unset = UNSET,
    decision: str | Unset = UNSET,
    result: str | Unset = UNSET,
    include_reads: str | Unset = UNSET,
    created_after: str | Unset = UNSET,
    created_before: str | Unset = UNSET,
) -> str:
    """Export agent acts

     The acts the same filters select, as CSV with a header row, oldest first. At most 50000 acts fit in
    one export: a filter that selects more answers 400, so narrow the time range and export in parts.

    Args:
        employee_id (str | Unset): Acts of this employee
        user_id (str | Unset): Acts done for this person
        turn_id (str | Unset): Acts of this turn
        mission_id (str | Unset): Acts of this mission's runs
        lineage_id (str | Unset): Acts of this lineage
        tool (str | Unset): Calls of this tool
        decision (str | Unset): Allowed, NeedsApproval or Refused
        result (str | Unset): Started, Succeeded, Failed or NotPerformed
        include_reads (str | Unset): Whether calls that only read are included (default false)
        created_after (str | Unset): Calls after this time (UTC)
        created_before (str | Unset): Calls before this time (UTC)

    """

    return await client.call_async(
        _get_kwargs(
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
        ),
        _parse_response,
    )
