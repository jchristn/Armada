from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.reliability_summary import ReliabilitySummary
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    tenant_id: str | Unset = UNSET,
    model: str | Unset = UNSET,
    employee: str | Unset = UNSET,
    duty: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    include_evaluation: bool | Unset = UNSET,
    from_utc: str | Unset = UNSET,
    to_utc: str | Unset = UNSET,
    sort: str | Unset = UNSET,
    descending: bool | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["tenantId"] = tenant_id

    params["model"] = model

    params["employee"] = employee

    params["duty"] = duty

    params["vesselId"] = vessel_id

    params["includeEvaluation"] = include_evaluation

    params["fromUtc"] = from_utc

    params["toUtc"] = to_utc

    params["sort"] = sort

    params["descending"] = descending

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/reliability/summary",
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> ReliabilitySummary:
    if response.status_code == 200:
        response_200 = ReliabilitySummary.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    tenant_id: str | Unset = UNSET,
    model: str | Unset = UNSET,
    employee: str | Unset = UNSET,
    duty: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    include_evaluation: bool | Unset = UNSET,
    from_utc: str | Unset = UNSET,
    to_utc: str | Unset = UNSET,
    sort: str | Unset = UNSET,
    descending: bool | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> ReliabilitySummary:
    """Reliability per model and employee

     Pipeline reliability per (model, employee) over a window, counted from stage outcomes (one per
    attempt): attempts, completed, failed, relaunched, repairs, tier-ups, unclassified, completionRate
    (completed over completed, failed and tiered up), unclassifiedRate, failure kinds, runtime failure
    kinds and the median duration, plus totals. The window defaults to the last 14 days and may be at
    most 90; production attempts only unless includeEvaluation. Sorted and paged on the server. A global
    admin sees every tenant (tenantId filters); everyone else their own tenant. Captain sessions are
    refused. 400 for a bad date, sort, or window.

    Args:
        tenant_id (str | Unset): Tenant filter (global admins only; ignored otherwise)
        model (str | Unset): Model (exact, case-insensitive)
        employee (str | Unset): Employee ID or name
        duty (str | Unset): Duty, for example Build or Judge
        vessel_id (str | Unset): Vessel filter (vsl_ prefix)
        include_evaluation (bool | Unset): true to include battery and evaluation attempts
            (default false)
        from_utc (str | Unset): Ended at or after (ISO 8601 UTC; default 14 days before toUtc)
        to_utc (str | Unset): Ended before (ISO 8601 UTC; default now)
        sort (str | Unset): Attempts (default), CompletionRate, UnclassifiedRate, Repairs,
            TierUps, Failures, Model or Employee
        descending (bool | Unset): Sort descending (default true)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 50)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same

    """

    return client.call(
        _get_kwargs(
            tenant_id=tenant_id,
            model=model,
            employee=employee,
            duty=duty,
            vessel_id=vessel_id,
            include_evaluation=include_evaluation,
            from_utc=from_utc,
            to_utc=to_utc,
            sort=sort,
            descending=descending,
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
    model: str | Unset = UNSET,
    employee: str | Unset = UNSET,
    duty: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    include_evaluation: bool | Unset = UNSET,
    from_utc: str | Unset = UNSET,
    to_utc: str | Unset = UNSET,
    sort: str | Unset = UNSET,
    descending: bool | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> ReliabilitySummary:
    """Reliability per model and employee

     Pipeline reliability per (model, employee) over a window, counted from stage outcomes (one per
    attempt): attempts, completed, failed, relaunched, repairs, tier-ups, unclassified, completionRate
    (completed over completed, failed and tiered up), unclassifiedRate, failure kinds, runtime failure
    kinds and the median duration, plus totals. The window defaults to the last 14 days and may be at
    most 90; production attempts only unless includeEvaluation. Sorted and paged on the server. A global
    admin sees every tenant (tenantId filters); everyone else their own tenant. Captain sessions are
    refused. 400 for a bad date, sort, or window.

    Args:
        tenant_id (str | Unset): Tenant filter (global admins only; ignored otherwise)
        model (str | Unset): Model (exact, case-insensitive)
        employee (str | Unset): Employee ID or name
        duty (str | Unset): Duty, for example Build or Judge
        vessel_id (str | Unset): Vessel filter (vsl_ prefix)
        include_evaluation (bool | Unset): true to include battery and evaluation attempts
            (default false)
        from_utc (str | Unset): Ended at or after (ISO 8601 UTC; default 14 days before toUtc)
        to_utc (str | Unset): Ended before (ISO 8601 UTC; default now)
        sort (str | Unset): Attempts (default), CompletionRate, UnclassifiedRate, Repairs,
            TierUps, Failures, Model or Employee
        descending (bool | Unset): Sort descending (default true)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 50)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same

    """

    return await client.call_async(
        _get_kwargs(
            tenant_id=tenant_id,
            model=model,
            employee=employee,
            duty=duty,
            vessel_id=vessel_id,
            include_evaluation=include_evaluation,
            from_utc=from_utc,
            to_utc=to_utc,
            sort=sort,
            descending=descending,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        ),
        _parse_response,
    )
