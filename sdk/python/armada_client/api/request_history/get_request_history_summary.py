from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.request_history_summary_result import RequestHistorySummaryResult
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    bucket_minutes: int | Unset = UNSET,
    from_utc: str | Unset = UNSET,
    to_utc: str | Unset = UNSET,
    method: str | Unset = UNSET,
    route: str | Unset = UNSET,
    status_code: int | Unset = UNSET,
    principal: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["bucketMinutes"] = bucket_minutes

    params["fromUtc"] = from_utc

    params["toUtc"] = to_utc

    params["method"] = method

    params["route"] = route

    params["statusCode"] = status_code

    params["principal"] = principal

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/request-history/summary",
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> RequestHistorySummaryResult:
    if response.status_code == 200:
        response_200 = RequestHistorySummaryResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    bucket_minutes: int | Unset = UNSET,
    from_utc: str | Unset = UNSET,
    to_utc: str | Unset = UNSET,
    method: str | Unset = UNSET,
    route: str | Unset = UNSET,
    status_code: int | Unset = UNSET,
    principal: str | Unset = UNSET,
) -> RequestHistorySummaryResult:
    """Summarize request history

     Returns aggregate counts and bucketed request activity for the supplied filters and time window. At
    most 1000 buckets: a window and bucketMinutes that would produce more is rejected with 400
    (Data.Code CollectionLimitExceeded).

    Args:
        bucket_minutes (int | Unset): Bucket width in minutes (default 15, 1 to 527040)
        from_utc (str | Unset): UTC summary start timestamp
        to_utc (str | Unset): UTC summary end timestamp
        method (str | Unset): Optional HTTP method filter
        route (str | Unset): Optional route/path filter
        status_code (int | Unset): Optional status-code filter
        principal (str | Unset): Optional principal filter

    """

    return client.call(
        _get_kwargs(
            bucket_minutes=bucket_minutes,
            from_utc=from_utc,
            to_utc=to_utc,
            method=method,
            route=route,
            status_code=status_code,
            principal=principal,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    bucket_minutes: int | Unset = UNSET,
    from_utc: str | Unset = UNSET,
    to_utc: str | Unset = UNSET,
    method: str | Unset = UNSET,
    route: str | Unset = UNSET,
    status_code: int | Unset = UNSET,
    principal: str | Unset = UNSET,
) -> RequestHistorySummaryResult:
    """Summarize request history

     Returns aggregate counts and bucketed request activity for the supplied filters and time window. At
    most 1000 buckets: a window and bucketMinutes that would produce more is rejected with 400
    (Data.Code CollectionLimitExceeded).

    Args:
        bucket_minutes (int | Unset): Bucket width in minutes (default 15, 1 to 527040)
        from_utc (str | Unset): UTC summary start timestamp
        to_utc (str | Unset): UTC summary end timestamp
        method (str | Unset): Optional HTTP method filter
        route (str | Unset): Optional route/path filter
        status_code (int | Unset): Optional status-code filter
        principal (str | Unset): Optional principal filter

    """

    return await client.call_async(
        _get_kwargs(
            bucket_minutes=bucket_minutes,
            from_utc=from_utc,
            to_utc=to_utc,
            method=method,
            route=route,
            status_code=status_code,
            principal=principal,
        ),
        _parse_response,
    )
