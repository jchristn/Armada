import datetime
from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_check_run import EnumerationResultOfCheckRun
from ...types import UNSET, Unset
from ...wire import utc_text


def _get_kwargs(
    *,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    workflow_profile_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    deployment_id: str | Unset = UNSET,
    type_: str | Unset = UNSET,
    status: str | Unset = UNSET,
    source: str | Unset = UNSET,
    provider_name: str | Unset = UNSET,
    external_id: str | Unset = UNSET,
    environment_name: str | Unset = UNSET,
    from_utc: datetime.datetime | Unset = UNSET,
    to_utc: datetime.datetime | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["workflowProfileId"] = workflow_profile_id

    params["vesselId"] = vessel_id

    params["missionId"] = mission_id

    params["voyageId"] = voyage_id

    params["deploymentId"] = deployment_id

    params["type"] = type_

    params["status"] = status

    params["source"] = source

    params["providerName"] = provider_name

    params["externalId"] = external_id

    params["environmentName"] = environment_name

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
        "url": "/api/v1/check-runs",
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfCheckRun:
    if response.status_code == 200:
        response_200 = EnumerationResultOfCheckRun.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    workflow_profile_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    deployment_id: str | Unset = UNSET,
    type_: str | Unset = UNSET,
    status: str | Unset = UNSET,
    source: str | Unset = UNSET,
    provider_name: str | Unset = UNSET,
    external_id: str | Unset = UNSET,
    environment_name: str | Unset = UNSET,
    from_utc: datetime.datetime | Unset = UNSET,
    to_utc: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfCheckRun:
    """List check runs

     Returns paginated build, test, deploy, and verification check runs.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 25)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        workflow_profile_id (str | Unset): Optional workflow-profile filter
        vessel_id (str | Unset): Optional vessel filter
        mission_id (str | Unset): Optional mission filter
        voyage_id (str | Unset): Optional voyage filter
        deployment_id (str | Unset): Optional deployment filter
        type_ (str | Unset): Optional check-type filter
        status (str | Unset): Optional check status filter
        source (str | Unset): Optional check source filter
        provider_name (str | Unset): Optional provider-name filter
        external_id (str | Unset): Optional provider external ID filter
        environment_name (str | Unset): Optional environment-name filter
        from_utc (datetime.datetime | Unset): Filter: fromUtc
        to_utc (datetime.datetime | Unset): Filter: toUtc

    """

    return client.call(
        _get_kwargs(
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            workflow_profile_id=workflow_profile_id,
            vessel_id=vessel_id,
            mission_id=mission_id,
            voyage_id=voyage_id,
            deployment_id=deployment_id,
            type_=type_,
            status=status,
            source=source,
            provider_name=provider_name,
            external_id=external_id,
            environment_name=environment_name,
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
    workflow_profile_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    deployment_id: str | Unset = UNSET,
    type_: str | Unset = UNSET,
    status: str | Unset = UNSET,
    source: str | Unset = UNSET,
    provider_name: str | Unset = UNSET,
    external_id: str | Unset = UNSET,
    environment_name: str | Unset = UNSET,
    from_utc: datetime.datetime | Unset = UNSET,
    to_utc: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfCheckRun:
    """List check runs

     Returns paginated build, test, deploy, and verification check runs.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 25)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        workflow_profile_id (str | Unset): Optional workflow-profile filter
        vessel_id (str | Unset): Optional vessel filter
        mission_id (str | Unset): Optional mission filter
        voyage_id (str | Unset): Optional voyage filter
        deployment_id (str | Unset): Optional deployment filter
        type_ (str | Unset): Optional check-type filter
        status (str | Unset): Optional check status filter
        source (str | Unset): Optional check source filter
        provider_name (str | Unset): Optional provider-name filter
        external_id (str | Unset): Optional provider external ID filter
        environment_name (str | Unset): Optional environment-name filter
        from_utc (datetime.datetime | Unset): Filter: fromUtc
        to_utc (datetime.datetime | Unset): Filter: toUtc

    """

    return await client.call_async(
        _get_kwargs(
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            workflow_profile_id=workflow_profile_id,
            vessel_id=vessel_id,
            mission_id=mission_id,
            voyage_id=voyage_id,
            deployment_id=deployment_id,
            type_=type_,
            status=status,
            source=source,
            provider_name=provider_name,
            external_id=external_id,
            environment_name=environment_name,
            from_utc=from_utc,
            to_utc=to_utc,
        ),
        _parse_response,
    )
