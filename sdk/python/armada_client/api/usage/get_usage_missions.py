from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.usage_mission_result import UsageMissionResult
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    captain_id: str | Unset = UNSET,
    harbor_id: str | Unset = UNSET,
    host_id: str | Unset = UNSET,
    runtime: str | Unset = UNSET,
    provider: str,
    account_key: str | Unset = UNSET,
    tenant_id: str | Unset = UNSET,
    from_: str,
    to: str,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    metric: str | Unset = UNSET,
    group_by: str | Unset = UNSET,
    bucket_minutes: str | Unset = UNSET,
    window: str | Unset = UNSET,
    model: str | Unset = UNSET,
    sort_by: str | Unset = UNSET,
    sort_direction: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["captainId"] = captain_id

    params["harborId"] = harbor_id

    params["hostId"] = host_id

    params["runtime"] = runtime

    params["provider"] = provider

    params["accountKey"] = account_key

    params["tenantId"] = tenant_id

    params["from"] = from_

    params["to"] = to

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["metric"] = metric

    params["groupBy"] = group_by

    params["bucketMinutes"] = bucket_minutes

    params["window"] = window

    params["model"] = model

    params["sortBy"] = sort_by

    params["sortDirection"] = sort_direction

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/usage/missions",
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> UsageMissionResult:
    if response.status_code == 200:
        response_200 = UsageMissionResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    captain_id: str | Unset = UNSET,
    harbor_id: str | Unset = UNSET,
    host_id: str | Unset = UNSET,
    runtime: str | Unset = UNSET,
    provider: str,
    account_key: str | Unset = UNSET,
    tenant_id: str | Unset = UNSET,
    from_: str,
    to: str,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    metric: str | Unset = UNSET,
    group_by: str | Unset = UNSET,
    bucket_minutes: str | Unset = UNSET,
    window: str | Unset = UNSET,
    model: str | Unset = UNSET,
    sort_by: str | Unset = UNSET,
    sort_direction: str | Unset = UNSET,
) -> UsageMissionResult:
    """Read usage attributed to completed missions

    Args:
        captain_id (str | Unset): Usage filter; UTC ranges are half-open [from,to), at most 90
            days
        harbor_id (str | Unset): Usage filter; UTC ranges are half-open [from,to), at most 90 days
        host_id (str | Unset): Usage filter; UTC ranges are half-open [from,to), at most 90 days
        runtime (str | Unset): Usage filter; UTC ranges are half-open [from,to), at most 90 days
        provider (str): Usage filter; UTC ranges are half-open [from,to), at most 90 days
        account_key (str | Unset): Usage filter; UTC ranges are half-open [from,to), at most 90
            days
        tenant_id (str | Unset): Explicit tenant (global administrator only; omission uses caller
            tenant)
        from_ (str): Usage filter; UTC ranges are half-open [from,to), at most 90 days
        to (str): Usage filter; UTC ranges are half-open [from,to), at most 90 days
        max_results (int | Unset): Most records to return, 1 to 100 (default 25)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        metric (str | Unset): Series or mission filter; buckets 5/60/360, metric limits/tokens,
            groupBy account/provider
        group_by (str | Unset): Series or mission filter; buckets 5/60/360, metric limits/tokens,
            groupBy account/provider
        bucket_minutes (str | Unset): Series or mission filter; buckets 5/60/360, metric
            limits/tokens, groupBy account/provider
        window (str | Unset): Series or mission filter; buckets 5/60/360, metric limits/tokens,
            groupBy account/provider
        model (str | Unset): Series or mission filter; buckets 5/60/360, metric limits/tokens,
            groupBy account/provider
        sort_by (str | Unset): Series or mission filter; buckets 5/60/360, metric limits/tokens,
            groupBy account/provider
        sort_direction (str | Unset): Series or mission filter; buckets 5/60/360, metric
            limits/tokens, groupBy account/provider

    """

    return client.call(
        _get_kwargs(
            captain_id=captain_id,
            harbor_id=harbor_id,
            host_id=host_id,
            runtime=runtime,
            provider=provider,
            account_key=account_key,
            tenant_id=tenant_id,
            from_=from_,
            to=to,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            metric=metric,
            group_by=group_by,
            bucket_minutes=bucket_minutes,
            window=window,
            model=model,
            sort_by=sort_by,
            sort_direction=sort_direction,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    captain_id: str | Unset = UNSET,
    harbor_id: str | Unset = UNSET,
    host_id: str | Unset = UNSET,
    runtime: str | Unset = UNSET,
    provider: str,
    account_key: str | Unset = UNSET,
    tenant_id: str | Unset = UNSET,
    from_: str,
    to: str,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    metric: str | Unset = UNSET,
    group_by: str | Unset = UNSET,
    bucket_minutes: str | Unset = UNSET,
    window: str | Unset = UNSET,
    model: str | Unset = UNSET,
    sort_by: str | Unset = UNSET,
    sort_direction: str | Unset = UNSET,
) -> UsageMissionResult:
    """Read usage attributed to completed missions

    Args:
        captain_id (str | Unset): Usage filter; UTC ranges are half-open [from,to), at most 90
            days
        harbor_id (str | Unset): Usage filter; UTC ranges are half-open [from,to), at most 90 days
        host_id (str | Unset): Usage filter; UTC ranges are half-open [from,to), at most 90 days
        runtime (str | Unset): Usage filter; UTC ranges are half-open [from,to), at most 90 days
        provider (str): Usage filter; UTC ranges are half-open [from,to), at most 90 days
        account_key (str | Unset): Usage filter; UTC ranges are half-open [from,to), at most 90
            days
        tenant_id (str | Unset): Explicit tenant (global administrator only; omission uses caller
            tenant)
        from_ (str): Usage filter; UTC ranges are half-open [from,to), at most 90 days
        to (str): Usage filter; UTC ranges are half-open [from,to), at most 90 days
        max_results (int | Unset): Most records to return, 1 to 100 (default 25)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        metric (str | Unset): Series or mission filter; buckets 5/60/360, metric limits/tokens,
            groupBy account/provider
        group_by (str | Unset): Series or mission filter; buckets 5/60/360, metric limits/tokens,
            groupBy account/provider
        bucket_minutes (str | Unset): Series or mission filter; buckets 5/60/360, metric
            limits/tokens, groupBy account/provider
        window (str | Unset): Series or mission filter; buckets 5/60/360, metric limits/tokens,
            groupBy account/provider
        model (str | Unset): Series or mission filter; buckets 5/60/360, metric limits/tokens,
            groupBy account/provider
        sort_by (str | Unset): Series or mission filter; buckets 5/60/360, metric limits/tokens,
            groupBy account/provider
        sort_direction (str | Unset): Series or mission filter; buckets 5/60/360, metric
            limits/tokens, groupBy account/provider

    """

    return await client.call_async(
        _get_kwargs(
            captain_id=captain_id,
            harbor_id=harbor_id,
            host_id=host_id,
            runtime=runtime,
            provider=provider,
            account_key=account_key,
            tenant_id=tenant_id,
            from_=from_,
            to=to,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            metric=metric,
            group_by=group_by,
            bucket_minutes=bucket_minutes,
            window=window,
            model=model,
            sort_by=sort_by,
            sort_direction=sort_direction,
        ),
        _parse_response,
    )
