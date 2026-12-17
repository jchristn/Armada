from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.token_usage_summary_result import TokenUsageSummaryResult
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    from_utc: str | Unset = UNSET,
    to_utc: str | Unset = UNSET,
    bucket_minutes: str | Unset = UNSET,
    model_limit: int | Unset = UNSET,
    model: str | Unset = UNSET,
    runtime: str | Unset = UNSET,
    source: str | Unset = UNSET,
    source_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
    harbor_id: str | Unset = UNSET,
    tenant_id: str | Unset = UNSET,
    user_id: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["fromUtc"] = from_utc

    params["toUtc"] = to_utc

    params["bucketMinutes"] = bucket_minutes

    params["modelLimit"] = model_limit

    params["model"] = model

    params["runtime"] = runtime

    params["source"] = source

    params["sourceId"] = source_id

    params["vesselId"] = vessel_id

    params["captainId"] = captain_id

    params["harborId"] = harbor_id

    params["tenantId"] = tenant_id

    params["userId"] = user_id

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/token-usage/summary",
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> TokenUsageSummaryResult:
    if response.status_code == 200:
        response_200 = TokenUsageSummaryResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    from_utc: str | Unset = UNSET,
    to_utc: str | Unset = UNSET,
    bucket_minutes: str | Unset = UNSET,
    model_limit: int | Unset = UNSET,
    model: str | Unset = UNSET,
    runtime: str | Unset = UNSET,
    source: str | Unset = UNSET,
    source_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
    harbor_id: str | Unset = UNSET,
    tenant_id: str | Unset = UNSET,
    user_id: str | Unset = UNSET,
) -> TokenUsageSummaryResult:
    """Summarize token usage

     Returns token usage aggregated into time buckets (with a per-model breakdown), a whole-window per-
    model aggregate ordered most-used first, and grand totals: the data behind the dashboard token-usage
    charts. At most 1000 buckets: a window and bucketMinutes that would produce more is rejected with
    400 (Data.Code CollectionLimitExceeded). ByModel and each bucket's Models list the modelLimit most-
    used models; the rest are summed into OtherModels (OtherModelCount says how many), so totals always
    add up. While Weathertop pricing is enabled (Settings Weathertop.Enabled) the summary, each bucket
    and each model breakdown also carry EstimatedCost (API-equivalent USD at published rates, computed
    locally) and Cost (displayed cost: reported USD where the harness gave one, otherwise the estimate,
    with coverage), plus CostByProvider and Pricing; while disabled those fields are null.

    Args:
        from_utc (str | Unset): UTC summary start timestamp (default now-24h)
        to_utc (str | Unset): UTC summary end timestamp (default now)
        bucket_minutes (str | Unset): Bucket width in minutes; fractional allowed, e.g. 0.5 for
            30-second buckets (default 15, at most 527040)
        model_limit (int | Unset): Most models broken out by name (default 10, 1 to 100); the rest
            are summed into OtherModels
        model (str | Unset): Optional model filter
        runtime (str | Unset): Optional runtime filter
        source (str | Unset): Optional source filter (mission, chat, planning, synthetic)
        source_id (str | Unset): Optional exact work or synthetic batch identifier
        vessel_id (str | Unset): Optional vessel filter
        captain_id (str | Unset): Optional captain filter
        harbor_id (str | Unset): Optional Harbor filter: usage of work that ran on this Harbor
        tenant_id (str | Unset): Optional tenant filter (admin only)
        user_id (str | Unset): Optional user filter (admin or tenant admin)

    """

    return client.call(
        _get_kwargs(
            from_utc=from_utc,
            to_utc=to_utc,
            bucket_minutes=bucket_minutes,
            model_limit=model_limit,
            model=model,
            runtime=runtime,
            source=source,
            source_id=source_id,
            vessel_id=vessel_id,
            captain_id=captain_id,
            harbor_id=harbor_id,
            tenant_id=tenant_id,
            user_id=user_id,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    from_utc: str | Unset = UNSET,
    to_utc: str | Unset = UNSET,
    bucket_minutes: str | Unset = UNSET,
    model_limit: int | Unset = UNSET,
    model: str | Unset = UNSET,
    runtime: str | Unset = UNSET,
    source: str | Unset = UNSET,
    source_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
    harbor_id: str | Unset = UNSET,
    tenant_id: str | Unset = UNSET,
    user_id: str | Unset = UNSET,
) -> TokenUsageSummaryResult:
    """Summarize token usage

     Returns token usage aggregated into time buckets (with a per-model breakdown), a whole-window per-
    model aggregate ordered most-used first, and grand totals: the data behind the dashboard token-usage
    charts. At most 1000 buckets: a window and bucketMinutes that would produce more is rejected with
    400 (Data.Code CollectionLimitExceeded). ByModel and each bucket's Models list the modelLimit most-
    used models; the rest are summed into OtherModels (OtherModelCount says how many), so totals always
    add up. While Weathertop pricing is enabled (Settings Weathertop.Enabled) the summary, each bucket
    and each model breakdown also carry EstimatedCost (API-equivalent USD at published rates, computed
    locally) and Cost (displayed cost: reported USD where the harness gave one, otherwise the estimate,
    with coverage), plus CostByProvider and Pricing; while disabled those fields are null.

    Args:
        from_utc (str | Unset): UTC summary start timestamp (default now-24h)
        to_utc (str | Unset): UTC summary end timestamp (default now)
        bucket_minutes (str | Unset): Bucket width in minutes; fractional allowed, e.g. 0.5 for
            30-second buckets (default 15, at most 527040)
        model_limit (int | Unset): Most models broken out by name (default 10, 1 to 100); the rest
            are summed into OtherModels
        model (str | Unset): Optional model filter
        runtime (str | Unset): Optional runtime filter
        source (str | Unset): Optional source filter (mission, chat, planning, synthetic)
        source_id (str | Unset): Optional exact work or synthetic batch identifier
        vessel_id (str | Unset): Optional vessel filter
        captain_id (str | Unset): Optional captain filter
        harbor_id (str | Unset): Optional Harbor filter: usage of work that ran on this Harbor
        tenant_id (str | Unset): Optional tenant filter (admin only)
        user_id (str | Unset): Optional user filter (admin or tenant admin)

    """

    return await client.call_async(
        _get_kwargs(
            from_utc=from_utc,
            to_utc=to_utc,
            bucket_minutes=bucket_minutes,
            model_limit=model_limit,
            model=model,
            runtime=runtime,
            source=source,
            source_id=source_id,
            vessel_id=vessel_id,
            captain_id=captain_id,
            harbor_id=harbor_id,
            tenant_id=tenant_id,
            user_id=user_id,
        ),
        _parse_response,
    )
