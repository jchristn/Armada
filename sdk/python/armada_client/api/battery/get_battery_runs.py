from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_battery_run import EnumerationResultOfBatteryRun
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    tenant_id: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
    status: str | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["tenantId"] = tenant_id

    params["captainId"] = captain_id

    params["status"] = status

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/battery/runs",
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfBatteryRun:
    if response.status_code == 200:
        response_200 = EnumerationResultOfBatteryRun.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    tenant_id: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
    status: str | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> EnumerationResultOfBatteryRun:
    """List battery runs

     One page of battery runs, newest first, without their per-task results. A global admin sees every
    tenant (tenantId filters); everyone else sees their own tenant. Captain sessions are refused. 400
    for an unknown status or a non-numeric page value.

    Args:
        tenant_id (str | Unset): Tenant filter (global admins only; ignored otherwise)
        captain_id (str | Unset): Captain filter (cpt_ prefix)
        status (str | Unset): Queued, Running, Completed, Failed or Cancelled
        max_results (int | Unset): Most records to return, 1 to 1000 (default 25)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same

    """

    return client.call(
        _get_kwargs(
            tenant_id=tenant_id,
            captain_id=captain_id,
            status=status,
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
    captain_id: str | Unset = UNSET,
    status: str | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> EnumerationResultOfBatteryRun:
    """List battery runs

     One page of battery runs, newest first, without their per-task results. A global admin sees every
    tenant (tenantId filters); everyone else sees their own tenant. Captain sessions are refused. 400
    for an unknown status or a non-numeric page value.

    Args:
        tenant_id (str | Unset): Tenant filter (global admins only; ignored otherwise)
        captain_id (str | Unset): Captain filter (cpt_ prefix)
        status (str | Unset): Queued, Running, Completed, Failed or Cancelled
        max_results (int | Unset): Most records to return, 1 to 1000 (default 25)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same

    """

    return await client.call_async(
        _get_kwargs(
            tenant_id=tenant_id,
            captain_id=captain_id,
            status=status,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        ),
        _parse_response,
    )
