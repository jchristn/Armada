import datetime
from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_release import EnumerationResultOfRelease
from ...models.post_releases_enumerate_status import PostReleasesEnumerateStatus
from ...models.release_query import ReleaseQuery
from ...types import UNSET, Unset
from ...wire import utc_text


def _get_kwargs(
    *,
    body: ReleaseQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    workflow_profile_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    check_run_id: str | Unset = UNSET,
    status: PostReleasesEnumerateStatus | Unset = UNSET,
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

    params["voyageId"] = voyage_id

    params["missionId"] = mission_id

    params["checkRunId"] = check_run_id

    json_status: str | Unset = UNSET
    if not isinstance(status, Unset):
        json_status = status.value

    params["status"] = json_status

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
        "url": "/api/v1/releases/enumerate",
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfRelease:
    if response.status_code == 200:
        response_200 = EnumerationResultOfRelease.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: ReleaseQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    workflow_profile_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    check_run_id: str | Unset = UNSET,
    status: PostReleasesEnumerateStatus | Unset = UNSET,
    search: str | Unset = UNSET,
    from_utc: datetime.datetime | Unset = UNSET,
    to_utc: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfRelease:
    """Enumerate releases

     Paginated release enumeration using a JSON body and optional querystring overrides.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        vessel_id (str | Unset): Filter: vesselId
        workflow_profile_id (str | Unset): Filter: workflowProfileId
        voyage_id (str | Unset): Filter: voyageId
        mission_id (str | Unset): Filter: missionId
        check_run_id (str | Unset): Filter: checkRunId
        status (PostReleasesEnumerateStatus | Unset): Filter: status
        search (str | Unset): Filter: search
        from_utc (datetime.datetime | Unset): Filter: fromUtc
        to_utc (datetime.datetime | Unset): Filter: toUtc
        body (ReleaseQuery | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            vessel_id=vessel_id,
            workflow_profile_id=workflow_profile_id,
            voyage_id=voyage_id,
            mission_id=mission_id,
            check_run_id=check_run_id,
            status=status,
            search=search,
            from_utc=from_utc,
            to_utc=to_utc,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: ReleaseQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    workflow_profile_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    check_run_id: str | Unset = UNSET,
    status: PostReleasesEnumerateStatus | Unset = UNSET,
    search: str | Unset = UNSET,
    from_utc: datetime.datetime | Unset = UNSET,
    to_utc: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfRelease:
    """Enumerate releases

     Paginated release enumeration using a JSON body and optional querystring overrides.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        vessel_id (str | Unset): Filter: vesselId
        workflow_profile_id (str | Unset): Filter: workflowProfileId
        voyage_id (str | Unset): Filter: voyageId
        mission_id (str | Unset): Filter: missionId
        check_run_id (str | Unset): Filter: checkRunId
        status (PostReleasesEnumerateStatus | Unset): Filter: status
        search (str | Unset): Filter: search
        from_utc (datetime.datetime | Unset): Filter: fromUtc
        to_utc (datetime.datetime | Unset): Filter: toUtc
        body (ReleaseQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            vessel_id=vessel_id,
            workflow_profile_id=workflow_profile_id,
            voyage_id=voyage_id,
            mission_id=mission_id,
            check_run_id=check_run_id,
            status=status,
            search=search,
            from_utc=from_utc,
            to_utc=to_utc,
        ),
        _parse_response,
    )
