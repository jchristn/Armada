from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_historical_timeline_entry import EnumerationResultOfHistoricalTimelineEntry
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    order: str | Unset = UNSET,
    objective_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    environment_id: str | Unset = UNSET,
    deployment_id: str | Unset = UNSET,
    incident_id: str | Unset = UNSET,
    postmortem_only: bool | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    actor: str | Unset = UNSET,
    text: str | Unset = UNSET,
    source_type: str | Unset = UNSET,
    from_utc: str | Unset = UNSET,
    to_utc: str | Unset = UNSET,
    exclude_read_requests: bool | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["order"] = order

    params["objectiveId"] = objective_id

    params["vesselId"] = vessel_id

    params["environmentId"] = environment_id

    params["deploymentId"] = deployment_id

    params["incidentId"] = incident_id

    params["postmortemOnly"] = postmortem_only

    params["missionId"] = mission_id

    params["voyageId"] = voyage_id

    params["actor"] = actor

    params["text"] = text

    params["sourceType"] = source_type

    params["fromUtc"] = from_utc

    params["toUtc"] = to_utc

    params["excludeReadRequests"] = exclude_read_requests

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/history",
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfHistoricalTimelineEntry:
    if response.status_code == 200:
        response_200 = EnumerationResultOfHistoricalTimelineEntry.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    order: str | Unset = UNSET,
    objective_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    environment_id: str | Unset = UNSET,
    deployment_id: str | Unset = UNSET,
    incident_id: str | Unset = UNSET,
    postmortem_only: bool | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    actor: str | Unset = UNSET,
    text: str | Unset = UNSET,
    source_type: str | Unset = UNSET,
    from_utc: str | Unset = UNSET,
    to_utc: str | Unset = UNSET,
    exclude_read_requests: bool | Unset = UNSET,
) -> EnumerationResultOfHistoricalTimelineEntry:
    """List historical timeline entries

     Returns a unified cross-entity timeline spanning missions, voyages, planning sessions, checks,
    requests, merge entries, and events.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 50)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        order (str | Unset): CreatedDescending (newest first, default) or CreatedAscending
        objective_id (str | Unset): Optional objective filter
        vessel_id (str | Unset): Optional vessel filter
        environment_id (str | Unset): Optional environment filter
        deployment_id (str | Unset): Optional deployment filter
        incident_id (str | Unset): Optional incident filter
        postmortem_only (bool | Unset): Optional flag that narrows results to incidents with
            postmortem data and directly linked lifecycle entries
        mission_id (str | Unset): Optional mission filter
        voyage_id (str | Unset): Optional voyage filter
        actor (str | Unset): Optional actor or principal filter
        text (str | Unset): Optional free-text search
        source_type (str | Unset): Optional comma-separated source types
        from_utc (str | Unset): Optional lower-bound UTC timestamp
        to_utc (str | Unset): Optional upper-bound UTC timestamp
        exclude_read_requests (bool | Unset): Optional flag that leaves out request-history
            entries for GET, HEAD, and OPTIONS requests

    """

    return client.call(
        _get_kwargs(
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            order=order,
            objective_id=objective_id,
            vessel_id=vessel_id,
            environment_id=environment_id,
            deployment_id=deployment_id,
            incident_id=incident_id,
            postmortem_only=postmortem_only,
            mission_id=mission_id,
            voyage_id=voyage_id,
            actor=actor,
            text=text,
            source_type=source_type,
            from_utc=from_utc,
            to_utc=to_utc,
            exclude_read_requests=exclude_read_requests,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    order: str | Unset = UNSET,
    objective_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    environment_id: str | Unset = UNSET,
    deployment_id: str | Unset = UNSET,
    incident_id: str | Unset = UNSET,
    postmortem_only: bool | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    actor: str | Unset = UNSET,
    text: str | Unset = UNSET,
    source_type: str | Unset = UNSET,
    from_utc: str | Unset = UNSET,
    to_utc: str | Unset = UNSET,
    exclude_read_requests: bool | Unset = UNSET,
) -> EnumerationResultOfHistoricalTimelineEntry:
    """List historical timeline entries

     Returns a unified cross-entity timeline spanning missions, voyages, planning sessions, checks,
    requests, merge entries, and events.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 50)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        order (str | Unset): CreatedDescending (newest first, default) or CreatedAscending
        objective_id (str | Unset): Optional objective filter
        vessel_id (str | Unset): Optional vessel filter
        environment_id (str | Unset): Optional environment filter
        deployment_id (str | Unset): Optional deployment filter
        incident_id (str | Unset): Optional incident filter
        postmortem_only (bool | Unset): Optional flag that narrows results to incidents with
            postmortem data and directly linked lifecycle entries
        mission_id (str | Unset): Optional mission filter
        voyage_id (str | Unset): Optional voyage filter
        actor (str | Unset): Optional actor or principal filter
        text (str | Unset): Optional free-text search
        source_type (str | Unset): Optional comma-separated source types
        from_utc (str | Unset): Optional lower-bound UTC timestamp
        to_utc (str | Unset): Optional upper-bound UTC timestamp
        exclude_read_requests (bool | Unset): Optional flag that leaves out request-history
            entries for GET, HEAD, and OPTIONS requests

    """

    return await client.call_async(
        _get_kwargs(
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            order=order,
            objective_id=objective_id,
            vessel_id=vessel_id,
            environment_id=environment_id,
            deployment_id=deployment_id,
            incident_id=incident_id,
            postmortem_only=postmortem_only,
            mission_id=mission_id,
            voyage_id=voyage_id,
            actor=actor,
            text=text,
            source_type=source_type,
            from_utc=from_utc,
            to_utc=to_utc,
            exclude_read_requests=exclude_read_requests,
        ),
        _parse_response,
    )
