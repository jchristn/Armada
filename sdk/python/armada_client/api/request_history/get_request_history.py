from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_request_history_entry import EnumerationResultOfRequestHistoryEntry
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    method: str | Unset = UNSET,
    route: str | Unset = UNSET,
    status_code: int | Unset = UNSET,
    principal: str | Unset = UNSET,
    tenant_id: str | Unset = UNSET,
    user_id: str | Unset = UNSET,
    credential_id: str | Unset = UNSET,
    is_success: bool | Unset = UNSET,
    from_utc: str | Unset = UNSET,
    to_utc: str | Unset = UNSET,
    bucket_minutes: int | Unset = UNSET,
    success_only: bool | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["method"] = method

    params["route"] = route

    params["statusCode"] = status_code

    params["principal"] = principal

    params["tenantId"] = tenant_id

    params["userId"] = user_id

    params["credentialId"] = credential_id

    params["isSuccess"] = is_success

    params["fromUtc"] = from_utc

    params["toUtc"] = to_utc

    params["bucketMinutes"] = bucket_minutes

    params["successOnly"] = success_only

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/request-history",
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfRequestHistoryEntry:
    if response.status_code == 200:
        response_200 = EnumerationResultOfRequestHistoryEntry.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    method: str | Unset = UNSET,
    route: str | Unset = UNSET,
    status_code: int | Unset = UNSET,
    principal: str | Unset = UNSET,
    tenant_id: str | Unset = UNSET,
    user_id: str | Unset = UNSET,
    credential_id: str | Unset = UNSET,
    is_success: bool | Unset = UNSET,
    from_utc: str | Unset = UNSET,
    to_utc: str | Unset = UNSET,
    bucket_minutes: int | Unset = UNSET,
    success_only: bool | Unset = UNSET,
) -> EnumerationResultOfRequestHistoryEntry:
    """List request-history entries

     Returns paginated captured REST requests scoped to the authenticated caller.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 25)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        method (str | Unset): Optional HTTP method filter
        route (str | Unset): Optional route/path filter
        status_code (int | Unset): Optional status-code filter
        principal (str | Unset): Optional principal filter
        tenant_id (str | Unset): Optional tenant filter (admin only)
        user_id (str | Unset): Optional user filter (admin or tenant admin)
        credential_id (str | Unset): Optional credential filter
        is_success (bool | Unset): Optional success-state filter
        from_utc (str | Unset): Optional lower bound UTC timestamp
        to_utc (str | Unset): Optional upper bound UTC timestamp
        bucket_minutes (int | Unset): Filter: bucketMinutes
        success_only (bool | Unset): Another name for isSuccess

    """

    return client.call(
        _get_kwargs(
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            method=method,
            route=route,
            status_code=status_code,
            principal=principal,
            tenant_id=tenant_id,
            user_id=user_id,
            credential_id=credential_id,
            is_success=is_success,
            from_utc=from_utc,
            to_utc=to_utc,
            bucket_minutes=bucket_minutes,
            success_only=success_only,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    method: str | Unset = UNSET,
    route: str | Unset = UNSET,
    status_code: int | Unset = UNSET,
    principal: str | Unset = UNSET,
    tenant_id: str | Unset = UNSET,
    user_id: str | Unset = UNSET,
    credential_id: str | Unset = UNSET,
    is_success: bool | Unset = UNSET,
    from_utc: str | Unset = UNSET,
    to_utc: str | Unset = UNSET,
    bucket_minutes: int | Unset = UNSET,
    success_only: bool | Unset = UNSET,
) -> EnumerationResultOfRequestHistoryEntry:
    """List request-history entries

     Returns paginated captured REST requests scoped to the authenticated caller.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 25)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        method (str | Unset): Optional HTTP method filter
        route (str | Unset): Optional route/path filter
        status_code (int | Unset): Optional status-code filter
        principal (str | Unset): Optional principal filter
        tenant_id (str | Unset): Optional tenant filter (admin only)
        user_id (str | Unset): Optional user filter (admin or tenant admin)
        credential_id (str | Unset): Optional credential filter
        is_success (bool | Unset): Optional success-state filter
        from_utc (str | Unset): Optional lower bound UTC timestamp
        to_utc (str | Unset): Optional upper bound UTC timestamp
        bucket_minutes (int | Unset): Filter: bucketMinutes
        success_only (bool | Unset): Another name for isSuccess

    """

    return await client.call_async(
        _get_kwargs(
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            method=method,
            route=route,
            status_code=status_code,
            principal=principal,
            tenant_id=tenant_id,
            user_id=user_id,
            credential_id=credential_id,
            is_success=is_success,
            from_utc=from_utc,
            to_utc=to_utc,
            bucket_minutes=bucket_minutes,
            success_only=success_only,
        ),
        _parse_response,
    )
