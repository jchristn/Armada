import datetime
from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_query import EnumerationQuery
from ...models.enumeration_result_of_objective_refinement_session import EnumerationResultOfObjectiveRefinementSession
from ...models.post_objectives_by_id_refinement_sessions_enumerate_order import (
    PostObjectivesByIdRefinementSessionsEnumerateOrder,
)
from ...types import UNSET, Unset
from ...wire import utc_text


def _get_kwargs(
    id: str,
    *,
    body: EnumerationQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    tenant_id: str | Unset = UNSET,
    user_id: str | Unset = UNSET,
    order: PostObjectivesByIdRefinementSessionsEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
    status: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["tenantId"] = tenant_id

    params["userId"] = user_id

    json_order: str | Unset = UNSET
    if not isinstance(order, Unset):
        json_order = order.value

    params["order"] = json_order

    json_created_after: str | Unset = UNSET
    if not isinstance(created_after, Unset):
        json_created_after = utc_text(created_after)
    params["createdAfter"] = json_created_after

    json_created_before: str | Unset = UNSET
    if not isinstance(created_before, Unset):
        json_created_before = utc_text(created_before)
    params["createdBefore"] = json_created_before

    params["status"] = status

    params["captainId"] = captain_id

    params["vesselId"] = vessel_id

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/objectives/{id}/refinement-sessions/enumerate".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfObjectiveRefinementSession:
    if response.status_code == 200:
        response_200 = EnumerationResultOfObjectiveRefinementSession.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    tenant_id: str | Unset = UNSET,
    user_id: str | Unset = UNSET,
    order: PostObjectivesByIdRefinementSessionsEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
    status: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
) -> EnumerationResultOfObjectiveRefinementSession:
    """Enumerate refinement sessions for a objective

     One page of the refinement sessions of one objective, paged in the database: most recently updated
    first (CreatedDescending, the default) or least recently updated first (CreatedAscending), id as the
    tie-break. Filters: status, captainId, vesselId, createdAfter, createdBefore; a global admin may
    narrow with tenantId and userId, a tenant admin with userId. Paging and filters come from the JSON
    body (EnumerationQuery) or the querystring (maxResults 1 to 1000, default 10, skip,
    continuationToken).

    Args:
        id (str): Objective ID (obj_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        tenant_id (str | Unset): Tenant filter for a global administrator
        user_id (str | Unset): Owner filter for an administrator
        order (PostObjectivesByIdRefinementSessionsEnumerateOrder | Unset): CreatedDescending
            (default) or CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        status (str | Unset): Filter: status
        captain_id (str | Unset): Filter: captainId
        vessel_id (str | Unset): Filter: vesselId
        body (EnumerationQuery | Unset):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            tenant_id=tenant_id,
            user_id=user_id,
            order=order,
            created_after=created_after,
            created_before=created_before,
            status=status,
            captain_id=captain_id,
            vessel_id=vessel_id,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    tenant_id: str | Unset = UNSET,
    user_id: str | Unset = UNSET,
    order: PostObjectivesByIdRefinementSessionsEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
    status: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
) -> EnumerationResultOfObjectiveRefinementSession:
    """Enumerate refinement sessions for a objective

     One page of the refinement sessions of one objective, paged in the database: most recently updated
    first (CreatedDescending, the default) or least recently updated first (CreatedAscending), id as the
    tie-break. Filters: status, captainId, vesselId, createdAfter, createdBefore; a global admin may
    narrow with tenantId and userId, a tenant admin with userId. Paging and filters come from the JSON
    body (EnumerationQuery) or the querystring (maxResults 1 to 1000, default 10, skip,
    continuationToken).

    Args:
        id (str): Objective ID (obj_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        tenant_id (str | Unset): Tenant filter for a global administrator
        user_id (str | Unset): Owner filter for an administrator
        order (PostObjectivesByIdRefinementSessionsEnumerateOrder | Unset): CreatedDescending
            (default) or CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        status (str | Unset): Filter: status
        captain_id (str | Unset): Filter: captainId
        vessel_id (str | Unset): Filter: vesselId
        body (EnumerationQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            tenant_id=tenant_id,
            user_id=user_id,
            order=order,
            created_after=created_after,
            created_before=created_before,
            status=status,
            captain_id=captain_id,
            vessel_id=vessel_id,
        ),
        _parse_response,
    )
