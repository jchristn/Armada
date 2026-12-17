from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_model_alert import EnumerationResultOfModelAlert
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    tenant_id: str | Unset = UNSET,
    status: str | Unset = UNSET,
    profile_id: str | Unset = UNSET,
    employee: str | Unset = UNSET,
    duty: str | Unset = UNSET,
    include_ignored: bool | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["tenantId"] = tenant_id

    params["status"] = status

    params["profileId"] = profile_id

    params["employee"] = employee

    params["duty"] = duty

    params["includeIgnored"] = include_ignored

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/model-alerts",
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfModelAlert:
    if response.status_code == 200:
        response_200 = EnumerationResultOfModelAlert.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    tenant_id: str | Unset = UNSET,
    status: str | Unset = UNSET,
    profile_id: str | Unset = UNSET,
    employee: str | Unset = UNSET,
    duty: str | Unset = UNSET,
    include_ignored: bool | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> EnumerationResultOfModelAlert:
    """List model alerts

     One page of model alerts (a scorecard threshold crossed for a model profile, revision group,
    employee and vessel scope), most recently raised first, each with its counts, applied-action record
    and suggested actions (with availability and the reason when unavailable). A global admin sees every
    tenant; everyone else sees their own tenant. Alerts are advisory: nothing changes until a suggested
    action is applied.

    Args:
        tenant_id (str | Unset): Tenant filter (global admins only; ignored otherwise)
        status (str | Unset): Open or Resolved (default both)
        profile_id (str | Unset): Model profile ID (mdl_ prefix)
        employee (str | Unset): Employee ID or name
        duty (str | Unset): Duty, for example Build or Judge
        include_ignored (bool | Unset): Include alerts hidden by Ignore (default true)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 100)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same

    """

    return client.call(
        _get_kwargs(
            tenant_id=tenant_id,
            status=status,
            profile_id=profile_id,
            employee=employee,
            duty=duty,
            include_ignored=include_ignored,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    tenant_id: str | Unset = UNSET,
    status: str | Unset = UNSET,
    profile_id: str | Unset = UNSET,
    employee: str | Unset = UNSET,
    duty: str | Unset = UNSET,
    include_ignored: bool | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> EnumerationResultOfModelAlert:
    """List model alerts

     One page of model alerts (a scorecard threshold crossed for a model profile, revision group,
    employee and vessel scope), most recently raised first, each with its counts, applied-action record
    and suggested actions (with availability and the reason when unavailable). A global admin sees every
    tenant; everyone else sees their own tenant. Alerts are advisory: nothing changes until a suggested
    action is applied.

    Args:
        tenant_id (str | Unset): Tenant filter (global admins only; ignored otherwise)
        status (str | Unset): Open or Resolved (default both)
        profile_id (str | Unset): Model profile ID (mdl_ prefix)
        employee (str | Unset): Employee ID or name
        duty (str | Unset): Duty, for example Build or Judge
        include_ignored (bool | Unset): Include alerts hidden by Ignore (default true)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 100)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same

    """

    return await client.call_async(
        _get_kwargs(
            tenant_id=tenant_id,
            status=status,
            profile_id=profile_id,
            employee=employee,
            duty=duty,
            include_ignored=include_ignored,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        ),
        _parse_response,
    )
