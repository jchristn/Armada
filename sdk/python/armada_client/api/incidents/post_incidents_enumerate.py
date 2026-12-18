from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_incident import EnumerationResultOfIncident
from ...models.incident_query import IncidentQuery
from ...models.post_incidents_enumerate_severity import PostIncidentsEnumerateSeverity
from ...models.post_incidents_enumerate_status import PostIncidentsEnumerateStatus
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: IncidentQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    environment_id: str | Unset = UNSET,
    deployment_id: str | Unset = UNSET,
    release_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    status: PostIncidentsEnumerateStatus | Unset = UNSET,
    severity: PostIncidentsEnumerateSeverity | Unset = UNSET,
    search: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["vesselId"] = vessel_id

    params["environmentId"] = environment_id

    params["deploymentId"] = deployment_id

    params["releaseId"] = release_id

    params["missionId"] = mission_id

    params["voyageId"] = voyage_id

    json_status: str | Unset = UNSET
    if not isinstance(status, Unset):
        json_status = status.value

    params["status"] = json_status

    json_severity: str | Unset = UNSET
    if not isinstance(severity, Unset):
        json_severity = severity.value

    params["severity"] = json_severity

    params["search"] = search

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/incidents/enumerate",
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfIncident:
    if response.status_code == 200:
        response_200 = EnumerationResultOfIncident.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: IncidentQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    environment_id: str | Unset = UNSET,
    deployment_id: str | Unset = UNSET,
    release_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    status: PostIncidentsEnumerateStatus | Unset = UNSET,
    severity: PostIncidentsEnumerateSeverity | Unset = UNSET,
    search: str | Unset = UNSET,
) -> EnumerationResultOfIncident:
    """Enumerate incidents

     Paginated incident enumeration using a JSON body and optional querystring overrides.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        vessel_id (str | Unset): Filter: vesselId
        environment_id (str | Unset): Filter: environmentId
        deployment_id (str | Unset): Filter: deploymentId
        release_id (str | Unset): Filter: releaseId
        mission_id (str | Unset): Filter: missionId
        voyage_id (str | Unset): Filter: voyageId
        status (PostIncidentsEnumerateStatus | Unset): Filter: status
        severity (PostIncidentsEnumerateSeverity | Unset): Filter: severity
        search (str | Unset): Filter: search
        body (IncidentQuery | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            vessel_id=vessel_id,
            environment_id=environment_id,
            deployment_id=deployment_id,
            release_id=release_id,
            mission_id=mission_id,
            voyage_id=voyage_id,
            status=status,
            severity=severity,
            search=search,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: IncidentQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    environment_id: str | Unset = UNSET,
    deployment_id: str | Unset = UNSET,
    release_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    status: PostIncidentsEnumerateStatus | Unset = UNSET,
    severity: PostIncidentsEnumerateSeverity | Unset = UNSET,
    search: str | Unset = UNSET,
) -> EnumerationResultOfIncident:
    """Enumerate incidents

     Paginated incident enumeration using a JSON body and optional querystring overrides.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        vessel_id (str | Unset): Filter: vesselId
        environment_id (str | Unset): Filter: environmentId
        deployment_id (str | Unset): Filter: deploymentId
        release_id (str | Unset): Filter: releaseId
        mission_id (str | Unset): Filter: missionId
        voyage_id (str | Unset): Filter: voyageId
        status (PostIncidentsEnumerateStatus | Unset): Filter: status
        severity (PostIncidentsEnumerateSeverity | Unset): Filter: severity
        search (str | Unset): Filter: search
        body (IncidentQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            vessel_id=vessel_id,
            environment_id=environment_id,
            deployment_id=deployment_id,
            release_id=release_id,
            mission_id=mission_id,
            voyage_id=voyage_id,
            status=status,
            severity=severity,
            search=search,
        ),
        _parse_response,
    )
