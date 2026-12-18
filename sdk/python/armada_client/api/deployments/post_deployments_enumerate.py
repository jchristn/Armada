import datetime
from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.deployment_query import DeploymentQuery
from ...models.enumeration_result_of_deployment import EnumerationResultOfDeployment
from ...models.post_deployments_enumerate_status import PostDeploymentsEnumerateStatus
from ...models.post_deployments_enumerate_verification_status import PostDeploymentsEnumerateVerificationStatus
from ...types import UNSET, Unset
from ...wire import utc_text


def _get_kwargs(
    *,
    body: DeploymentQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    workflow_profile_id: str | Unset = UNSET,
    environment_id: str | Unset = UNSET,
    environment_name: str | Unset = UNSET,
    release_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    check_run_id: str | Unset = UNSET,
    status: PostDeploymentsEnumerateStatus | Unset = UNSET,
    verification_status: PostDeploymentsEnumerateVerificationStatus | Unset = UNSET,
    search: str | Unset = UNSET,
    from_utc: datetime.datetime | Unset = UNSET,
    to_utc: datetime.datetime | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["vesselId"] = vessel_id

    params["workflowProfileId"] = workflow_profile_id

    params["environmentId"] = environment_id

    params["environmentName"] = environment_name

    params["releaseId"] = release_id

    params["missionId"] = mission_id

    params["voyageId"] = voyage_id

    params["checkRunId"] = check_run_id

    json_status: str | Unset = UNSET
    if not isinstance(status, Unset):
        json_status = status.value

    params["status"] = json_status

    json_verification_status: str | Unset = UNSET
    if not isinstance(verification_status, Unset):
        json_verification_status = verification_status.value

    params["verificationStatus"] = json_verification_status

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
        "url": "/api/v1/deployments/enumerate",
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfDeployment:
    if response.status_code == 200:
        response_200 = EnumerationResultOfDeployment.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: DeploymentQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    workflow_profile_id: str | Unset = UNSET,
    environment_id: str | Unset = UNSET,
    environment_name: str | Unset = UNSET,
    release_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    check_run_id: str | Unset = UNSET,
    status: PostDeploymentsEnumerateStatus | Unset = UNSET,
    verification_status: PostDeploymentsEnumerateVerificationStatus | Unset = UNSET,
    search: str | Unset = UNSET,
    from_utc: datetime.datetime | Unset = UNSET,
    to_utc: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfDeployment:
    """Enumerate deployments

     Paginated deployment enumeration using a JSON body and optional querystring overrides.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        vessel_id (str | Unset): Filter: vesselId
        workflow_profile_id (str | Unset): Filter: workflowProfileId
        environment_id (str | Unset): Filter: environmentId
        environment_name (str | Unset): Filter: environmentName
        release_id (str | Unset): Filter: releaseId
        mission_id (str | Unset): Filter: missionId
        voyage_id (str | Unset): Filter: voyageId
        check_run_id (str | Unset): Filter: checkRunId
        status (PostDeploymentsEnumerateStatus | Unset): Filter: status
        verification_status (PostDeploymentsEnumerateVerificationStatus | Unset): Filter:
            verificationStatus
        search (str | Unset): Filter: search
        from_utc (datetime.datetime | Unset): Filter: fromUtc
        to_utc (datetime.datetime | Unset): Filter: toUtc
        body (DeploymentQuery | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            vessel_id=vessel_id,
            workflow_profile_id=workflow_profile_id,
            environment_id=environment_id,
            environment_name=environment_name,
            release_id=release_id,
            mission_id=mission_id,
            voyage_id=voyage_id,
            check_run_id=check_run_id,
            status=status,
            verification_status=verification_status,
            search=search,
            from_utc=from_utc,
            to_utc=to_utc,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: DeploymentQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    workflow_profile_id: str | Unset = UNSET,
    environment_id: str | Unset = UNSET,
    environment_name: str | Unset = UNSET,
    release_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    check_run_id: str | Unset = UNSET,
    status: PostDeploymentsEnumerateStatus | Unset = UNSET,
    verification_status: PostDeploymentsEnumerateVerificationStatus | Unset = UNSET,
    search: str | Unset = UNSET,
    from_utc: datetime.datetime | Unset = UNSET,
    to_utc: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfDeployment:
    """Enumerate deployments

     Paginated deployment enumeration using a JSON body and optional querystring overrides.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        vessel_id (str | Unset): Filter: vesselId
        workflow_profile_id (str | Unset): Filter: workflowProfileId
        environment_id (str | Unset): Filter: environmentId
        environment_name (str | Unset): Filter: environmentName
        release_id (str | Unset): Filter: releaseId
        mission_id (str | Unset): Filter: missionId
        voyage_id (str | Unset): Filter: voyageId
        check_run_id (str | Unset): Filter: checkRunId
        status (PostDeploymentsEnumerateStatus | Unset): Filter: status
        verification_status (PostDeploymentsEnumerateVerificationStatus | Unset): Filter:
            verificationStatus
        search (str | Unset): Filter: search
        from_utc (datetime.datetime | Unset): Filter: fromUtc
        to_utc (datetime.datetime | Unset): Filter: toUtc
        body (DeploymentQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            vessel_id=vessel_id,
            workflow_profile_id=workflow_profile_id,
            environment_id=environment_id,
            environment_name=environment_name,
            release_id=release_id,
            mission_id=mission_id,
            voyage_id=voyage_id,
            check_run_id=check_run_id,
            status=status,
            verification_status=verification_status,
            search=search,
            from_utc=from_utc,
            to_utc=to_utc,
        ),
        _parse_response,
    )
