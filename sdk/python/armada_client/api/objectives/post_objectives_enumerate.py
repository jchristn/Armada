import datetime
from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_objective import EnumerationResultOfObjective
from ...models.objective_query import ObjectiveQuery
from ...models.post_objectives_enumerate_backlog_state import PostObjectivesEnumerateBacklogState
from ...models.post_objectives_enumerate_effort import PostObjectivesEnumerateEffort
from ...models.post_objectives_enumerate_kind import PostObjectivesEnumerateKind
from ...models.post_objectives_enumerate_priority import PostObjectivesEnumeratePriority
from ...models.post_objectives_enumerate_status import PostObjectivesEnumerateStatus
from ...types import UNSET, Unset
from ...wire import utc_text


def _get_kwargs(
    *,
    body: ObjectiveQuery | Unset = UNSET,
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
    status: PostObjectivesEnumerateStatus | Unset = UNSET,
    backlog_state: PostObjectivesEnumerateBacklogState | Unset = UNSET,
    kind: PostObjectivesEnumerateKind | Unset = UNSET,
    priority: PostObjectivesEnumeratePriority | Unset = UNSET,
    effort: PostObjectivesEnumerateEffort | Unset = UNSET,
    target_version: str | Unset = UNSET,
    search: str | Unset = UNSET,
    from_utc: datetime.datetime | Unset = UNSET,
    to_utc: datetime.datetime | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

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

    json_status: str | Unset = UNSET
    if not isinstance(status, Unset):
        json_status = status.value

    params["status"] = json_status

    json_backlog_state: str | Unset = UNSET
    if not isinstance(backlog_state, Unset):
        json_backlog_state = backlog_state.value

    params["backlogState"] = json_backlog_state

    json_kind: str | Unset = UNSET
    if not isinstance(kind, Unset):
        json_kind = kind.value

    params["kind"] = json_kind

    json_priority: str | Unset = UNSET
    if not isinstance(priority, Unset):
        json_priority = priority.value

    params["priority"] = json_priority

    json_effort: str | Unset = UNSET
    if not isinstance(effort, Unset):
        json_effort = effort.value

    params["effort"] = json_effort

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
        "method": "post",
        "url": "/api/v1/objectives/enumerate",
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfObjective:
    if response.status_code == 200:
        response_200 = EnumerationResultOfObjective.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: ObjectiveQuery | Unset = UNSET,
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
    status: PostObjectivesEnumerateStatus | Unset = UNSET,
    backlog_state: PostObjectivesEnumerateBacklogState | Unset = UNSET,
    kind: PostObjectivesEnumerateKind | Unset = UNSET,
    priority: PostObjectivesEnumeratePriority | Unset = UNSET,
    effort: PostObjectivesEnumerateEffort | Unset = UNSET,
    target_version: str | Unset = UNSET,
    search: str | Unset = UNSET,
    from_utc: datetime.datetime | Unset = UNSET,
    to_utc: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfObjective:
    """Enumerate objectives

     One page of objectives, paged in the database (most recently updated first, id as the tie-break;
    maxResults 1 to 1000, default 50), from a JSON body and optional querystring overrides.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        owner (str | Unset): Filter: owner
        category (str | Unset): Filter: category
        parent_objective_id (str | Unset): Filter: parentObjectiveId
        vessel_id (str | Unset): Filter: vesselId
        fleet_id (str | Unset): Filter: fleetId
        planning_session_id (str | Unset): Filter: planningSessionId
        voyage_id (str | Unset): Filter: voyageId
        mission_id (str | Unset): Filter: missionId
        check_run_id (str | Unset): Filter: checkRunId
        release_id (str | Unset): Filter: releaseId
        deployment_id (str | Unset): Filter: deploymentId
        incident_id (str | Unset): Filter: incidentId
        tag (str | Unset): Filter: tag
        status (PostObjectivesEnumerateStatus | Unset): Filter: status
        backlog_state (PostObjectivesEnumerateBacklogState | Unset): Filter: backlogState
        kind (PostObjectivesEnumerateKind | Unset): Filter: kind
        priority (PostObjectivesEnumeratePriority | Unset): Filter: priority
        effort (PostObjectivesEnumerateEffort | Unset): Filter: effort
        target_version (str | Unset): Filter: targetVersion
        search (str | Unset): Filter: search
        from_utc (datetime.datetime | Unset): Filter: fromUtc
        to_utc (datetime.datetime | Unset): Filter: toUtc
        body (ObjectiveQuery | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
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
    body: ObjectiveQuery | Unset = UNSET,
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
    status: PostObjectivesEnumerateStatus | Unset = UNSET,
    backlog_state: PostObjectivesEnumerateBacklogState | Unset = UNSET,
    kind: PostObjectivesEnumerateKind | Unset = UNSET,
    priority: PostObjectivesEnumeratePriority | Unset = UNSET,
    effort: PostObjectivesEnumerateEffort | Unset = UNSET,
    target_version: str | Unset = UNSET,
    search: str | Unset = UNSET,
    from_utc: datetime.datetime | Unset = UNSET,
    to_utc: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfObjective:
    """Enumerate objectives

     One page of objectives, paged in the database (most recently updated first, id as the tie-break;
    maxResults 1 to 1000, default 50), from a JSON body and optional querystring overrides.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        owner (str | Unset): Filter: owner
        category (str | Unset): Filter: category
        parent_objective_id (str | Unset): Filter: parentObjectiveId
        vessel_id (str | Unset): Filter: vesselId
        fleet_id (str | Unset): Filter: fleetId
        planning_session_id (str | Unset): Filter: planningSessionId
        voyage_id (str | Unset): Filter: voyageId
        mission_id (str | Unset): Filter: missionId
        check_run_id (str | Unset): Filter: checkRunId
        release_id (str | Unset): Filter: releaseId
        deployment_id (str | Unset): Filter: deploymentId
        incident_id (str | Unset): Filter: incidentId
        tag (str | Unset): Filter: tag
        status (PostObjectivesEnumerateStatus | Unset): Filter: status
        backlog_state (PostObjectivesEnumerateBacklogState | Unset): Filter: backlogState
        kind (PostObjectivesEnumerateKind | Unset): Filter: kind
        priority (PostObjectivesEnumeratePriority | Unset): Filter: priority
        effort (PostObjectivesEnumerateEffort | Unset): Filter: effort
        target_version (str | Unset): Filter: targetVersion
        search (str | Unset): Filter: search
        from_utc (datetime.datetime | Unset): Filter: fromUtc
        to_utc (datetime.datetime | Unset): Filter: toUtc
        body (ObjectiveQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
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
