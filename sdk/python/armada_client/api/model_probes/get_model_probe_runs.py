from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_model_probe_run import EnumerationResultOfModelProbeRun
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    tenant_id: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
    model_endpoint_id: str | Unset = UNSET,
    status: str | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["tenantId"] = tenant_id

    params["captainId"] = captain_id

    params["modelEndpointId"] = model_endpoint_id

    params["status"] = status

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/model-probe-runs",
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfModelProbeRun:
    if response.status_code == 200:
        response_200 = EnumerationResultOfModelProbeRun.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    tenant_id: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
    model_endpoint_id: str | Unset = UNSET,
    status: str | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> EnumerationResultOfModelProbeRun:
    """List Evaluate runs

     One page of Evaluate runs, newest first, without their per-probe results. A global admin sees every
    tenant; everyone else sees their own tenant.

    Args:
        tenant_id (str | Unset): Tenant filter (global admins only; ignored otherwise)
        captain_id (str | Unset): Captain filter (cpt_ prefix)
        model_endpoint_id (str | Unset): Model endpoint filter (mep_ prefix)
        status (str | Unset): Queued, Running, Completed, or Failed
        max_results (int | Unset): Most records to return, 1 to 1000 (default 100)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same

    """

    return client.call(
        _get_kwargs(
            tenant_id=tenant_id,
            captain_id=captain_id,
            model_endpoint_id=model_endpoint_id,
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
    model_endpoint_id: str | Unset = UNSET,
    status: str | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> EnumerationResultOfModelProbeRun:
    """List Evaluate runs

     One page of Evaluate runs, newest first, without their per-probe results. A global admin sees every
    tenant; everyone else sees their own tenant.

    Args:
        tenant_id (str | Unset): Tenant filter (global admins only; ignored otherwise)
        captain_id (str | Unset): Captain filter (cpt_ prefix)
        model_endpoint_id (str | Unset): Model endpoint filter (mep_ prefix)
        status (str | Unset): Queued, Running, Completed, or Failed
        max_results (int | Unset): Most records to return, 1 to 1000 (default 100)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same

    """

    return await client.call_async(
        _get_kwargs(
            tenant_id=tenant_id,
            captain_id=captain_id,
            model_endpoint_id=model_endpoint_id,
            status=status,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        ),
        _parse_response,
    )
