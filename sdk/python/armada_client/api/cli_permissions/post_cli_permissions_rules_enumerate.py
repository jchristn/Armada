from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_query import EnumerationQuery
from ...models.enumeration_result_of_cli_permission_rule import EnumerationResultOfCliPermissionRule
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: EnumerationQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
    employee_id: str | Unset = UNSET,
    scope: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["vesselId"] = vessel_id

    params["captainId"] = captain_id

    params["employeeId"] = employee_id

    params["scope"] = scope

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/cli-permissions/rules/enumerate",
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfCliPermissionRule:
    if response.status_code == 200:
        response_200 = EnumerationResultOfCliPermissionRule.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
    employee_id: str | Unset = UNSET,
    scope: str | Unset = UNSET,
) -> EnumerationResultOfCliPermissionRule:
    """Enumerate CLI permission rules

     One page of the rules visible to the caller (the caller's tenant plus rules for every tenant; global
    admins see all), newest first, counted and cut in the database. Filters: vesselId and captainId
    (body or querystring) and employeeId and scope (querystring: Global, Vessel, Captain, or Employee).
    Paging and filters come from the JSON body (EnumerationQuery) or the querystring (maxResults 1 to
    1000, default 10, skip, continuationToken).

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        vessel_id (str | Unset): Filter: vesselId
        captain_id (str | Unset): Filter: captainId
        employee_id (str | Unset): Filter: employeeId
        scope (str | Unset): Filter: scope
        body (EnumerationQuery | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            vessel_id=vessel_id,
            captain_id=captain_id,
            employee_id=employee_id,
            scope=scope,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
    employee_id: str | Unset = UNSET,
    scope: str | Unset = UNSET,
) -> EnumerationResultOfCliPermissionRule:
    """Enumerate CLI permission rules

     One page of the rules visible to the caller (the caller's tenant plus rules for every tenant; global
    admins see all), newest first, counted and cut in the database. Filters: vesselId and captainId
    (body or querystring) and employeeId and scope (querystring: Global, Vessel, Captain, or Employee).
    Paging and filters come from the JSON body (EnumerationQuery) or the querystring (maxResults 1 to
    1000, default 10, skip, continuationToken).

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        vessel_id (str | Unset): Filter: vesselId
        captain_id (str | Unset): Filter: captainId
        employee_id (str | Unset): Filter: employeeId
        scope (str | Unset): Filter: scope
        body (EnumerationQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            vessel_id=vessel_id,
            captain_id=captain_id,
            employee_id=employee_id,
            scope=scope,
        ),
        _parse_response,
    )
