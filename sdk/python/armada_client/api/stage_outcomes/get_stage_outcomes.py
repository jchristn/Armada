from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_stage_outcome import EnumerationResultOfStageOutcome
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    tenant_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
    employee: str | Unset = UNSET,
    duty: str | Unset = UNSET,
    model: str | Unset = UNSET,
    suspected_cause: str | Unset = UNSET,
    cause_source: str | Unset = UNSET,
    disposition: str | Unset = UNSET,
    is_evaluation: bool | Unset = UNSET,
    from_utc: str | Unset = UNSET,
    to_utc: str | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["tenantId"] = tenant_id

    params["missionId"] = mission_id

    params["voyageId"] = voyage_id

    params["vesselId"] = vessel_id

    params["captainId"] = captain_id

    params["employee"] = employee

    params["duty"] = duty

    params["model"] = model

    params["suspectedCause"] = suspected_cause

    params["causeSource"] = cause_source

    params["disposition"] = disposition

    params["isEvaluation"] = is_evaluation

    params["fromUtc"] = from_utc

    params["toUtc"] = to_utc

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/stage-outcomes",
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfStageOutcome:
    if response.status_code == 200:
        response_200 = EnumerationResultOfStageOutcome.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    tenant_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
    employee: str | Unset = UNSET,
    duty: str | Unset = UNSET,
    model: str | Unset = UNSET,
    suspected_cause: str | Unset = UNSET,
    cause_source: str | Unset = UNSET,
    disposition: str | Unset = UNSET,
    is_evaluation: bool | Unset = UNSET,
    from_utc: str | Unset = UNSET,
    to_utc: str | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> EnumerationResultOfStageOutcome:
    """List stage outcomes

     One page of stage outcomes (one per stage attempt), newest first. A global admin sees every tenant
    (tenantId filters); everyone else sees their own tenant. Filters are optional; enum filters take the
    names of FailureCauseEnum, FailureCauseSourceEnum and StageDispositionEnum.

    Args:
        tenant_id (str | Unset): Tenant filter (global admins only; ignored otherwise)
        mission_id (str | Unset): Mission filter (msn_ prefix)
        voyage_id (str | Unset): Voyage filter (vyg_ prefix)
        vessel_id (str | Unset): Vessel filter (vsl_ prefix)
        captain_id (str | Unset): Captain filter (cpt_ prefix)
        employee (str | Unset): Employee ID or name
        duty (str | Unset): Duty, for example Build or Judge
        model (str | Unset): Model (exact, case-insensitive)
        suspected_cause (str | Unset): Protocol, InstructionFollowing, ToolUse, Context,
            Capability, NotTheModel, Unknown, Mixed, or None
        cause_source (str | Unset): None, Rule, Judge, or Manual
        disposition (str | Unset): Completed, Relaunched, OutputRepair, TieredUp, Failed,
            Interrupted, Cancelled, or Pending
        is_evaluation (bool | Unset): true for evaluation attempts only, false for production only
        from_utc (str | Unset): Ended at or after (ISO 8601 UTC)
        to_utc (str | Unset): Ended before (ISO 8601 UTC)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 100)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same

    """

    return client.call(
        _get_kwargs(
            tenant_id=tenant_id,
            mission_id=mission_id,
            voyage_id=voyage_id,
            vessel_id=vessel_id,
            captain_id=captain_id,
            employee=employee,
            duty=duty,
            model=model,
            suspected_cause=suspected_cause,
            cause_source=cause_source,
            disposition=disposition,
            is_evaluation=is_evaluation,
            from_utc=from_utc,
            to_utc=to_utc,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    tenant_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
    employee: str | Unset = UNSET,
    duty: str | Unset = UNSET,
    model: str | Unset = UNSET,
    suspected_cause: str | Unset = UNSET,
    cause_source: str | Unset = UNSET,
    disposition: str | Unset = UNSET,
    is_evaluation: bool | Unset = UNSET,
    from_utc: str | Unset = UNSET,
    to_utc: str | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> EnumerationResultOfStageOutcome:
    """List stage outcomes

     One page of stage outcomes (one per stage attempt), newest first. A global admin sees every tenant
    (tenantId filters); everyone else sees their own tenant. Filters are optional; enum filters take the
    names of FailureCauseEnum, FailureCauseSourceEnum and StageDispositionEnum.

    Args:
        tenant_id (str | Unset): Tenant filter (global admins only; ignored otherwise)
        mission_id (str | Unset): Mission filter (msn_ prefix)
        voyage_id (str | Unset): Voyage filter (vyg_ prefix)
        vessel_id (str | Unset): Vessel filter (vsl_ prefix)
        captain_id (str | Unset): Captain filter (cpt_ prefix)
        employee (str | Unset): Employee ID or name
        duty (str | Unset): Duty, for example Build or Judge
        model (str | Unset): Model (exact, case-insensitive)
        suspected_cause (str | Unset): Protocol, InstructionFollowing, ToolUse, Context,
            Capability, NotTheModel, Unknown, Mixed, or None
        cause_source (str | Unset): None, Rule, Judge, or Manual
        disposition (str | Unset): Completed, Relaunched, OutputRepair, TieredUp, Failed,
            Interrupted, Cancelled, or Pending
        is_evaluation (bool | Unset): true for evaluation attempts only, false for production only
        from_utc (str | Unset): Ended at or after (ISO 8601 UTC)
        to_utc (str | Unset): Ended before (ISO 8601 UTC)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 100)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same

    """

    return await client.call_async(
        _get_kwargs(
            tenant_id=tenant_id,
            mission_id=mission_id,
            voyage_id=voyage_id,
            vessel_id=vessel_id,
            captain_id=captain_id,
            employee=employee,
            duty=duty,
            model=model,
            suspected_cause=suspected_cause,
            cause_source=cause_source,
            disposition=disposition,
            is_evaluation=is_evaluation,
            from_utc=from_utc,
            to_utc=to_utc,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        ),
        _parse_response,
    )
