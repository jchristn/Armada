import datetime
from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_workflow_profile import EnumerationResultOfWorkflowProfile
from ...models.post_workflow_profiles_enumerate_scope import PostWorkflowProfilesEnumerateScope
from ...models.workflow_profile_query import WorkflowProfileQuery
from ...types import UNSET, Unset
from ...wire import utc_text


def _get_kwargs(
    *,
    body: WorkflowProfileQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    scope: PostWorkflowProfilesEnumerateScope | Unset = UNSET,
    fleet_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    search: str | Unset = UNSET,
    active: bool | Unset = UNSET,
    from_utc: datetime.datetime | Unset = UNSET,
    to_utc: datetime.datetime | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    json_scope: str | Unset = UNSET
    if not isinstance(scope, Unset):
        json_scope = scope.value

    params["scope"] = json_scope

    params["fleetId"] = fleet_id

    params["vesselId"] = vessel_id

    params["search"] = search

    params["active"] = active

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
        "url": "/api/v1/workflow-profiles/enumerate",
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfWorkflowProfile:
    if response.status_code == 200:
        response_200 = EnumerationResultOfWorkflowProfile.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: WorkflowProfileQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    scope: PostWorkflowProfilesEnumerateScope | Unset = UNSET,
    fleet_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    search: str | Unset = UNSET,
    active: bool | Unset = UNSET,
    from_utc: datetime.datetime | Unset = UNSET,
    to_utc: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfWorkflowProfile:
    """Enumerate workflow profiles

     Paginated workflow-profile enumeration with body or query filters.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        scope (PostWorkflowProfilesEnumerateScope | Unset): Filter: scope
        fleet_id (str | Unset): Filter: fleetId
        vessel_id (str | Unset): Filter: vesselId
        search (str | Unset): Filter: search
        active (bool | Unset): Filter: active
        from_utc (datetime.datetime | Unset): Filter: fromUtc
        to_utc (datetime.datetime | Unset): Filter: toUtc
        body (WorkflowProfileQuery | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            scope=scope,
            fleet_id=fleet_id,
            vessel_id=vessel_id,
            search=search,
            active=active,
            from_utc=from_utc,
            to_utc=to_utc,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: WorkflowProfileQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    scope: PostWorkflowProfilesEnumerateScope | Unset = UNSET,
    fleet_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    search: str | Unset = UNSET,
    active: bool | Unset = UNSET,
    from_utc: datetime.datetime | Unset = UNSET,
    to_utc: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfWorkflowProfile:
    """Enumerate workflow profiles

     Paginated workflow-profile enumeration with body or query filters.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        scope (PostWorkflowProfilesEnumerateScope | Unset): Filter: scope
        fleet_id (str | Unset): Filter: fleetId
        vessel_id (str | Unset): Filter: vesselId
        search (str | Unset): Filter: search
        active (bool | Unset): Filter: active
        from_utc (datetime.datetime | Unset): Filter: fromUtc
        to_utc (datetime.datetime | Unset): Filter: toUtc
        body (WorkflowProfileQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            scope=scope,
            fleet_id=fleet_id,
            vessel_id=vessel_id,
            search=search,
            active=active,
            from_utc=from_utc,
            to_utc=to_utc,
        ),
        _parse_response,
    )
