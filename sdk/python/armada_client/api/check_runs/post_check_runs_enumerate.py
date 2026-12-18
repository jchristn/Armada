import datetime
from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.check_run_query import CheckRunQuery
from ...models.enumeration_result_of_check_run import EnumerationResultOfCheckRun
from ...models.post_check_runs_enumerate_source import PostCheckRunsEnumerateSource
from ...models.post_check_runs_enumerate_status import PostCheckRunsEnumerateStatus
from ...models.post_check_runs_enumerate_type import PostCheckRunsEnumerateType
from ...types import UNSET, Unset
from ...wire import utc_text


def _get_kwargs(
    *,
    body: CheckRunQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    workflow_profile_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    deployment_id: str | Unset = UNSET,
    type_: PostCheckRunsEnumerateType | Unset = UNSET,
    status: PostCheckRunsEnumerateStatus | Unset = UNSET,
    source: PostCheckRunsEnumerateSource | Unset = UNSET,
    provider_name: str | Unset = UNSET,
    external_id: str | Unset = UNSET,
    environment_name: str | Unset = UNSET,
    from_utc: datetime.datetime | Unset = UNSET,
    to_utc: datetime.datetime | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["workflowProfileId"] = workflow_profile_id

    params["vesselId"] = vessel_id

    params["missionId"] = mission_id

    params["voyageId"] = voyage_id

    params["deploymentId"] = deployment_id

    json_type_: str | Unset = UNSET
    if not isinstance(type_, Unset):
        json_type_ = type_.value

    params["type"] = json_type_

    json_status: str | Unset = UNSET
    if not isinstance(status, Unset):
        json_status = status.value

    params["status"] = json_status

    json_source: str | Unset = UNSET
    if not isinstance(source, Unset):
        json_source = source.value

    params["source"] = json_source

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
        "method": "post",
        "url": "/api/v1/check-runs/enumerate",
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfCheckRun:
    if response.status_code == 200:
        response_200 = EnumerationResultOfCheckRun.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: CheckRunQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    workflow_profile_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    deployment_id: str | Unset = UNSET,
    type_: PostCheckRunsEnumerateType | Unset = UNSET,
    status: PostCheckRunsEnumerateStatus | Unset = UNSET,
    source: PostCheckRunsEnumerateSource | Unset = UNSET,
    provider_name: str | Unset = UNSET,
    external_id: str | Unset = UNSET,
    environment_name: str | Unset = UNSET,
    from_utc: datetime.datetime | Unset = UNSET,
    to_utc: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfCheckRun:
    """Enumerate check runs

     Paginated check-run enumeration with body or query filters.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        workflow_profile_id (str | Unset): Filter: workflowProfileId
        vessel_id (str | Unset): Filter: vesselId
        mission_id (str | Unset): Filter: missionId
        voyage_id (str | Unset): Filter: voyageId
        deployment_id (str | Unset): Filter: deploymentId
        type_ (PostCheckRunsEnumerateType | Unset): Filter: type
        status (PostCheckRunsEnumerateStatus | Unset): Filter: status
        source (PostCheckRunsEnumerateSource | Unset): Filter: source
        provider_name (str | Unset): Filter: providerName
        external_id (str | Unset): Filter: externalId
        environment_name (str | Unset): Filter: environmentName
        from_utc (datetime.datetime | Unset): Filter: fromUtc
        to_utc (datetime.datetime | Unset): Filter: toUtc
        body (CheckRunQuery | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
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
    body: CheckRunQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    workflow_profile_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    deployment_id: str | Unset = UNSET,
    type_: PostCheckRunsEnumerateType | Unset = UNSET,
    status: PostCheckRunsEnumerateStatus | Unset = UNSET,
    source: PostCheckRunsEnumerateSource | Unset = UNSET,
    provider_name: str | Unset = UNSET,
    external_id: str | Unset = UNSET,
    environment_name: str | Unset = UNSET,
    from_utc: datetime.datetime | Unset = UNSET,
    to_utc: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfCheckRun:
    """Enumerate check runs

     Paginated check-run enumeration with body or query filters.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        workflow_profile_id (str | Unset): Filter: workflowProfileId
        vessel_id (str | Unset): Filter: vesselId
        mission_id (str | Unset): Filter: missionId
        voyage_id (str | Unset): Filter: voyageId
        deployment_id (str | Unset): Filter: deploymentId
        type_ (PostCheckRunsEnumerateType | Unset): Filter: type
        status (PostCheckRunsEnumerateStatus | Unset): Filter: status
        source (PostCheckRunsEnumerateSource | Unset): Filter: source
        provider_name (str | Unset): Filter: providerName
        external_id (str | Unset): Filter: externalId
        environment_name (str | Unset): Filter: environmentName
        from_utc (datetime.datetime | Unset): Filter: fromUtc
        to_utc (datetime.datetime | Unset): Filter: toUtc
        body (CheckRunQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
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
