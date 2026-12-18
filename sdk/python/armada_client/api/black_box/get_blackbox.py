from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_black_box_entry_summary import EnumerationResultOfBlackBoxEntrySummary
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    tenant_id: str | Unset = UNSET,
    fleet_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
    harbor_id: str | Unset = UNSET,
    subject_type: str | Unset = UNSET,
    phase: str | Unset = UNSET,
    step: str | Unset = UNSET,
    kind: str | Unset = UNSET,
    triage: str | Unset = UNSET,
    resolution: str | Unset = UNSET,
    state: str | Unset = UNSET,
    capture_mode: str | Unset = UNSET,
    fingerprint: str | Unset = UNSET,
    pinned: bool | Unset = UNSET,
    is_current: bool | Unset = UNSET,
    resilience_scope: bool | Unset = UNSET,
    path: str | Unset = UNSET,
    created_after: str | Unset = UNSET,
    created_before: str | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    order: str | Unset = UNSET,
    user_id: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["tenantId"] = tenant_id

    params["fleetId"] = fleet_id

    params["vesselId"] = vessel_id

    params["voyageId"] = voyage_id

    params["missionId"] = mission_id

    params["captainId"] = captain_id

    params["harborId"] = harbor_id

    params["subjectType"] = subject_type

    params["phase"] = phase

    params["step"] = step

    params["kind"] = kind

    params["triage"] = triage

    params["resolution"] = resolution

    params["state"] = state

    params["captureMode"] = capture_mode

    params["fingerprint"] = fingerprint

    params["pinned"] = pinned

    params["isCurrent"] = is_current

    params["resilienceScope"] = resilience_scope

    params["path"] = path

    params["createdAfter"] = created_after

    params["createdBefore"] = created_before

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["order"] = order

    params["userId"] = user_id

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/blackbox",
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfBlackBoxEntrySummary:
    if response.status_code == 200:
        response_200 = EnumerationResultOfBlackBoxEntrySummary.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    tenant_id: str | Unset = UNSET,
    fleet_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
    harbor_id: str | Unset = UNSET,
    subject_type: str | Unset = UNSET,
    phase: str | Unset = UNSET,
    step: str | Unset = UNSET,
    kind: str | Unset = UNSET,
    triage: str | Unset = UNSET,
    resolution: str | Unset = UNSET,
    state: str | Unset = UNSET,
    capture_mode: str | Unset = UNSET,
    fingerprint: str | Unset = UNSET,
    pinned: bool | Unset = UNSET,
    is_current: bool | Unset = UNSET,
    resilience_scope: bool | Unset = UNSET,
    path: str | Unset = UNSET,
    created_after: str | Unset = UNSET,
    created_before: str | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    order: str | Unset = UNSET,
    user_id: str | Unset = UNSET,
) -> EnumerationResultOfBlackBoxEntrySummary:
    """List black box entries

     One page of the black box entries visible to the caller (global admins every tenant, tenant admins
    their tenant, users their own), newest first. Filters are optional; enum filters take the names of
    BlackBoxPhaseEnum, BlackBoxStepEnum, MissionFailureKindEnum, BlackBoxTriageEnum,
    BlackBoxResolutionEnum, BlackBoxStateEnum, BlackBoxCaptureModeEnum and BlackBoxSubjectTypeEnum; path
    matches any file role; resilienceScope selects Armada's handoff and landing failures.

    Args:
        tenant_id (str | Unset): Tenant filter (global admins only; ignored otherwise)
        fleet_id (str | Unset): Fleet filter (flt_ prefix)
        vessel_id (str | Unset): Vessel filter (vsl_ prefix)
        voyage_id (str | Unset): Voyage filter (vyg_ prefix)
        mission_id (str | Unset): Mission filter (msn_ prefix)
        captain_id (str | Unset): Captain filter (cpt_ prefix)
        harbor_id (str | Unset): Harbor filter (hbr_ prefix)
        subject_type (str | Unset): Mission or Voyage
        phase (str | Unset): Phase (BlackBoxPhaseEnum)
        step (str | Unset): Step (BlackBoxStepEnum)
        kind (str | Unset): Failure kind (MissionFailureKindEnum)
        triage (str | Unset): Triage verdict (BlackBoxTriageEnum)
        resolution (str | Unset): Resolution (BlackBoxResolutionEnum)
        state (str | Unset): State (BlackBoxStateEnum)
        capture_mode (str | Unset): Inline, Sweeper or Backfill
        fingerprint (str | Unset): Failure fingerprint
        pinned (bool | Unset): Pinned entries only (true) or unpinned only (false)
        is_current (bool | Unset): Current entries only (true) or superseded only (false)
        resilience_scope (bool | Unset): Entries in Armada's handoff and landing scope (true) or
            outside it (false)
        path (str | Unset): Repository path recorded in any file role
        created_after (str | Unset): Created at or after (ISO 8601 UTC)
        created_before (str | Unset): Created before (ISO 8601 UTC)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        order (str | Unset): CreatedDescending (default) or CreatedAscending
        user_id (str | Unset): Owner filter for an administrator

    """

    return client.call(
        _get_kwargs(
            tenant_id=tenant_id,
            fleet_id=fleet_id,
            vessel_id=vessel_id,
            voyage_id=voyage_id,
            mission_id=mission_id,
            captain_id=captain_id,
            harbor_id=harbor_id,
            subject_type=subject_type,
            phase=phase,
            step=step,
            kind=kind,
            triage=triage,
            resolution=resolution,
            state=state,
            capture_mode=capture_mode,
            fingerprint=fingerprint,
            pinned=pinned,
            is_current=is_current,
            resilience_scope=resilience_scope,
            path=path,
            created_after=created_after,
            created_before=created_before,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            order=order,
            user_id=user_id,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    tenant_id: str | Unset = UNSET,
    fleet_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
    harbor_id: str | Unset = UNSET,
    subject_type: str | Unset = UNSET,
    phase: str | Unset = UNSET,
    step: str | Unset = UNSET,
    kind: str | Unset = UNSET,
    triage: str | Unset = UNSET,
    resolution: str | Unset = UNSET,
    state: str | Unset = UNSET,
    capture_mode: str | Unset = UNSET,
    fingerprint: str | Unset = UNSET,
    pinned: bool | Unset = UNSET,
    is_current: bool | Unset = UNSET,
    resilience_scope: bool | Unset = UNSET,
    path: str | Unset = UNSET,
    created_after: str | Unset = UNSET,
    created_before: str | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    order: str | Unset = UNSET,
    user_id: str | Unset = UNSET,
) -> EnumerationResultOfBlackBoxEntrySummary:
    """List black box entries

     One page of the black box entries visible to the caller (global admins every tenant, tenant admins
    their tenant, users their own), newest first. Filters are optional; enum filters take the names of
    BlackBoxPhaseEnum, BlackBoxStepEnum, MissionFailureKindEnum, BlackBoxTriageEnum,
    BlackBoxResolutionEnum, BlackBoxStateEnum, BlackBoxCaptureModeEnum and BlackBoxSubjectTypeEnum; path
    matches any file role; resilienceScope selects Armada's handoff and landing failures.

    Args:
        tenant_id (str | Unset): Tenant filter (global admins only; ignored otherwise)
        fleet_id (str | Unset): Fleet filter (flt_ prefix)
        vessel_id (str | Unset): Vessel filter (vsl_ prefix)
        voyage_id (str | Unset): Voyage filter (vyg_ prefix)
        mission_id (str | Unset): Mission filter (msn_ prefix)
        captain_id (str | Unset): Captain filter (cpt_ prefix)
        harbor_id (str | Unset): Harbor filter (hbr_ prefix)
        subject_type (str | Unset): Mission or Voyage
        phase (str | Unset): Phase (BlackBoxPhaseEnum)
        step (str | Unset): Step (BlackBoxStepEnum)
        kind (str | Unset): Failure kind (MissionFailureKindEnum)
        triage (str | Unset): Triage verdict (BlackBoxTriageEnum)
        resolution (str | Unset): Resolution (BlackBoxResolutionEnum)
        state (str | Unset): State (BlackBoxStateEnum)
        capture_mode (str | Unset): Inline, Sweeper or Backfill
        fingerprint (str | Unset): Failure fingerprint
        pinned (bool | Unset): Pinned entries only (true) or unpinned only (false)
        is_current (bool | Unset): Current entries only (true) or superseded only (false)
        resilience_scope (bool | Unset): Entries in Armada's handoff and landing scope (true) or
            outside it (false)
        path (str | Unset): Repository path recorded in any file role
        created_after (str | Unset): Created at or after (ISO 8601 UTC)
        created_before (str | Unset): Created before (ISO 8601 UTC)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        order (str | Unset): CreatedDescending (default) or CreatedAscending
        user_id (str | Unset): Owner filter for an administrator

    """

    return await client.call_async(
        _get_kwargs(
            tenant_id=tenant_id,
            fleet_id=fleet_id,
            vessel_id=vessel_id,
            voyage_id=voyage_id,
            mission_id=mission_id,
            captain_id=captain_id,
            harbor_id=harbor_id,
            subject_type=subject_type,
            phase=phase,
            step=step,
            kind=kind,
            triage=triage,
            resolution=resolution,
            state=state,
            capture_mode=capture_mode,
            fingerprint=fingerprint,
            pinned=pinned,
            is_current=is_current,
            resilience_scope=resilience_scope,
            path=path,
            created_after=created_after,
            created_before=created_before,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            order=order,
            user_id=user_id,
        ),
        _parse_response,
    )
