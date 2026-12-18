import datetime
from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_objective import EnumerationResultOfObjective
from ...types import UNSET, Unset
from ...wire import utc_text


def _get_kwargs(
    *,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    owner: str | Unset = UNSET,
    category: str | Unset = UNSET,
    parent_objective_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    fleet_id: str | Unset = UNSET,
    planning_session_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    check_run_id: str | Unset = UNSET,
    release_id: str | Unset = UNSET,
    deployment_id: str | Unset = UNSET,
    incident_id: str | Unset = UNSET,
    tag: str | Unset = UNSET,
    status: str | Unset = UNSET,
    backlog_state: str | Unset = UNSET,
    kind: str | Unset = UNSET,
    priority: str | Unset = UNSET,
    effort: str | Unset = UNSET,
    target_version: str | Unset = UNSET,
    search: str | Unset = UNSET,
    from_utc: datetime.datetime | Unset = UNSET,
    to_utc: datetime.datetime | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["owner"] = owner

    params["category"] = category

    params["parentObjectiveId"] = parent_objective_id

    params["vesselId"] = vessel_id

    params["fleetId"] = fleet_id

    params["planningSessionId"] = planning_session_id

    params["voyageId"] = voyage_id

    params["missionId"] = mission_id

    params["checkRunId"] = check_run_id

    params["releaseId"] = release_id

    params["deploymentId"] = deployment_id

    params["incidentId"] = incident_id

    params["tag"] = tag

    params["status"] = status

    params["backlogState"] = backlog_state

    params["kind"] = kind

    params["priority"] = priority

    params["effort"] = effort

    params["targetVersion"] = target_version

    params["search"] = search

    json_from_utc: str | Unset = UNSET
    if not isinstance(from_utc, Unset):
        json_from_utc = utc_text(from_utc)
    params["fromUtc"] = json_from_utc

    json_to_utc: str | Unset = UNSET
    if not isinstance(to_utc, Unset):
        json_to_utc = utc_text(to_utc)
    params["toUtc"] = json_to_utc

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/objectives",
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfObjective:
    if response.status_code == 200:
        response_200 = EnumerationResultOfObjective.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    owner: str | Unset = UNSET,
    category: str | Unset = UNSET,
    parent_objective_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    fleet_id: str | Unset = UNSET,
    planning_session_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    check_run_id: str | Unset = UNSET,
    release_id: str | Unset = UNSET,
    deployment_id: str | Unset = UNSET,
    incident_id: str | Unset = UNSET,
    tag: str | Unset = UNSET,
    status: str | Unset = UNSET,
    backlog_state: str | Unset = UNSET,
    kind: str | Unset = UNSET,
    priority: str | Unset = UNSET,
    effort: str | Unset = UNSET,
    target_version: str | Unset = UNSET,
    search: str | Unset = UNSET,
    from_utc: datetime.datetime | Unset = UNSET,
    to_utc: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfObjective:
    """List objectives

     Returns one page of objective and intake-style records tied to repositories, planning, releases,
    deployments, and incidents, paged in the database (most recently updated first, id as the tie-break;
    maxResults 1 to 1000, default 50). Each list on an objective is bounded: configuration lists by
    MaxConfigItems (256), link id lists by MaxLinkedIds (1000).

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 50)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        owner (str | Unset): Optional owner filter
        category (str | Unset): Optional category filter
        parent_objective_id (str | Unset): Optional parent objective filter
        vessel_id (str | Unset): Optional vessel filter
        fleet_id (str | Unset): Optional fleet filter
        planning_session_id (str | Unset): Optional planning-session filter
        voyage_id (str | Unset): Optional voyage filter
        mission_id (str | Unset): Optional mission filter
        check_run_id (str | Unset): Optional check-run filter
        release_id (str | Unset): Optional release filter
        deployment_id (str | Unset): Optional deployment filter
        incident_id (str | Unset): Optional incident filter
        tag (str | Unset): Optional tag filter
        status (str | Unset): Optional status filter
        backlog_state (str | Unset): Optional backlog-state filter
        kind (str | Unset): Optional kind filter
        priority (str | Unset): Optional priority filter
        effort (str | Unset): Optional effort filter
        target_version (str | Unset): Optional target-version filter
        search (str | Unset): Optional free-text search
        from_utc (datetime.datetime | Unset): Filter: fromUtc
        to_utc (datetime.datetime | Unset): Filter: toUtc

    """

    return client.call(
        _get_kwargs(
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            owner=owner,
            category=category,
            parent_objective_id=parent_objective_id,
            vessel_id=vessel_id,
            fleet_id=fleet_id,
            planning_session_id=planning_session_id,
            voyage_id=voyage_id,
            mission_id=mission_id,
            check_run_id=check_run_id,
            release_id=release_id,
            deployment_id=deployment_id,
            incident_id=incident_id,
            tag=tag,
            status=status,
            backlog_state=backlog_state,
            kind=kind,
            priority=priority,
            effort=effort,
            target_version=target_version,
            search=search,
            from_utc=from_utc,
            to_utc=to_utc,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    owner: str | Unset = UNSET,
    category: str | Unset = UNSET,
    parent_objective_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    fleet_id: str | Unset = UNSET,
    planning_session_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    check_run_id: str | Unset = UNSET,
    release_id: str | Unset = UNSET,
    deployment_id: str | Unset = UNSET,
    incident_id: str | Unset = UNSET,
    tag: str | Unset = UNSET,
    status: str | Unset = UNSET,
    backlog_state: str | Unset = UNSET,
    kind: str | Unset = UNSET,
    priority: str | Unset = UNSET,
    effort: str | Unset = UNSET,
    target_version: str | Unset = UNSET,
    search: str | Unset = UNSET,
    from_utc: datetime.datetime | Unset = UNSET,
    to_utc: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfObjective:
    """List objectives

     Returns one page of objective and intake-style records tied to repositories, planning, releases,
    deployments, and incidents, paged in the database (most recently updated first, id as the tie-break;
    maxResults 1 to 1000, default 50). Each list on an objective is bounded: configuration lists by
    MaxConfigItems (256), link id lists by MaxLinkedIds (1000).

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 50)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        owner (str | Unset): Optional owner filter
        category (str | Unset): Optional category filter
        parent_objective_id (str | Unset): Optional parent objective filter
        vessel_id (str | Unset): Optional vessel filter
        fleet_id (str | Unset): Optional fleet filter
        planning_session_id (str | Unset): Optional planning-session filter
        voyage_id (str | Unset): Optional voyage filter
        mission_id (str | Unset): Optional mission filter
        check_run_id (str | Unset): Optional check-run filter
        release_id (str | Unset): Optional release filter
        deployment_id (str | Unset): Optional deployment filter
        incident_id (str | Unset): Optional incident filter
        tag (str | Unset): Optional tag filter
        status (str | Unset): Optional status filter
        backlog_state (str | Unset): Optional backlog-state filter
        kind (str | Unset): Optional kind filter
        priority (str | Unset): Optional priority filter
        effort (str | Unset): Optional effort filter
        target_version (str | Unset): Optional target-version filter
        search (str | Unset): Optional free-text search
        from_utc (datetime.datetime | Unset): Filter: fromUtc
        to_utc (datetime.datetime | Unset): Filter: toUtc

    """

    return await client.call_async(
        _get_kwargs(
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            owner=owner,
            category=category,
            parent_objective_id=parent_objective_id,
            vessel_id=vessel_id,
            fleet_id=fleet_id,
            planning_session_id=planning_session_id,
            voyage_id=voyage_id,
            mission_id=mission_id,
            check_run_id=check_run_id,
            release_id=release_id,
            deployment_id=deployment_id,
            incident_id=incident_id,
            tag=tag,
            status=status,
            backlog_state=backlog_state,
            kind=kind,
            priority=priority,
            effort=effort,
            target_version=target_version,
            search=search,
            from_utc=from_utc,
            to_utc=to_utc,
        ),
        _parse_response,
    )
