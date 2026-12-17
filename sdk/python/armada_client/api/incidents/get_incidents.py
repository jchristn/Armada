from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_incident import EnumerationResultOfIncident
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    environment_id: str | Unset = UNSET,
    deployment_id: str | Unset = UNSET,
    release_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    status: str | Unset = UNSET,
    severity: str | Unset = UNSET,
    search: str | Unset = UNSET,
) -> dict[str, Any]:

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

    params["status"] = status

    params["severity"] = severity

    params["search"] = search

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/incidents",
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfIncident:
    if response.status_code == 200:
        response_200 = EnumerationResultOfIncident.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    environment_id: str | Unset = UNSET,
    deployment_id: str | Unset = UNSET,
    release_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    status: str | Unset = UNSET,
    severity: str | Unset = UNSET,
    search: str | Unset = UNSET,
) -> EnumerationResultOfIncident:
    """List incidents

     Returns paginated incident records tied to deployments, releases, environments, and hotfix work.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 50)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        vessel_id (str | Unset): Optional vessel filter
        environment_id (str | Unset): Optional environment filter
        deployment_id (str | Unset): Optional deployment filter
        release_id (str | Unset): Optional release filter
        mission_id (str | Unset): Optional mission filter
        voyage_id (str | Unset): Optional voyage filter
        status (str | Unset): Optional status filter
        severity (str | Unset): Optional severity filter
        search (str | Unset): Optional free-text search

    """

    return client.call(
        _get_kwargs(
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
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    environment_id: str | Unset = UNSET,
    deployment_id: str | Unset = UNSET,
    release_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    status: str | Unset = UNSET,
    severity: str | Unset = UNSET,
    search: str | Unset = UNSET,
) -> EnumerationResultOfIncident:
    """List incidents

     Returns paginated incident records tied to deployments, releases, environments, and hotfix work.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 50)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        vessel_id (str | Unset): Optional vessel filter
        environment_id (str | Unset): Optional environment filter
        deployment_id (str | Unset): Optional deployment filter
        release_id (str | Unset): Optional release filter
        mission_id (str | Unset): Optional mission filter
        voyage_id (str | Unset): Optional voyage filter
        status (str | Unset): Optional status filter
        severity (str | Unset): Optional severity filter
        search (str | Unset): Optional free-text search

    """

    return await client.call_async(
        _get_kwargs(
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
