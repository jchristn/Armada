import datetime
from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_request_history_entry import EnumerationResultOfRequestHistoryEntry
from ...models.request_history_query import RequestHistoryQuery
from ...types import UNSET, Unset
from ...wire import utc_text


def _get_kwargs(
    *,
    body: RequestHistoryQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    tenant_id: str | Unset = UNSET,
    user_id: str | Unset = UNSET,
    credential_id: str | Unset = UNSET,
    principal: str | Unset = UNSET,
    method: str | Unset = UNSET,
    route: str | Unset = UNSET,
    status_code: int | Unset = UNSET,
    is_success: bool | Unset = UNSET,
    from_utc: datetime.datetime | Unset = UNSET,
    to_utc: datetime.datetime | Unset = UNSET,
    bucket_minutes: int | Unset = UNSET,
    success_only: bool | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["tenantId"] = tenant_id

    params["userId"] = user_id

    params["credentialId"] = credential_id

    params["principal"] = principal

    params["method"] = method

    params["route"] = route

    params["statusCode"] = status_code

    params["isSuccess"] = is_success

    json_from_utc: str | Unset = UNSET
    if not isinstance(from_utc, Unset):
        json_from_utc = utc_text(from_utc)
    params["fromUtc"] = json_from_utc

    json_to_utc: str | Unset = UNSET
    if not isinstance(to_utc, Unset):
        json_to_utc = utc_text(to_utc)
    params["toUtc"] = json_to_utc

    params["bucketMinutes"] = bucket_minutes

    params["successOnly"] = success_only

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/request-history/enumerate",
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfRequestHistoryEntry:
    if response.status_code == 200:
        response_200 = EnumerationResultOfRequestHistoryEntry.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: RequestHistoryQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    tenant_id: str | Unset = UNSET,
    user_id: str | Unset = UNSET,
    credential_id: str | Unset = UNSET,
    principal: str | Unset = UNSET,
    method: str | Unset = UNSET,
    route: str | Unset = UNSET,
    status_code: int | Unset = UNSET,
    is_success: bool | Unset = UNSET,
    from_utc: datetime.datetime | Unset = UNSET,
    to_utc: datetime.datetime | Unset = UNSET,
    bucket_minutes: int | Unset = UNSET,
    success_only: bool | Unset = UNSET,
) -> EnumerationResultOfRequestHistoryEntry:
    """Enumerate request-history entries

     One page of request-history entries scoped to the authenticated caller. The JSON body
    (RequestHistoryQuery) carries the filters, MaxResults (1 to 1000, default 25), Skip and
    ContinuationToken; querystring values override it.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        tenant_id (str | Unset): Tenant filter for a global administrator
        user_id (str | Unset): Owner filter for an administrator
        credential_id (str | Unset): Filter: credentialId
        principal (str | Unset): Filter: principal
        method (str | Unset): Filter: method
        route (str | Unset): Filter: route
        status_code (int | Unset): Filter: statusCode
        is_success (bool | Unset): Filter: isSuccess
        from_utc (datetime.datetime | Unset): Filter: fromUtc
        to_utc (datetime.datetime | Unset): Filter: toUtc
        bucket_minutes (int | Unset): Filter: bucketMinutes
        success_only (bool | Unset): Another name for isSuccess
        body (RequestHistoryQuery | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            tenant_id=tenant_id,
            user_id=user_id,
            credential_id=credential_id,
            principal=principal,
            method=method,
            route=route,
            status_code=status_code,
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
    body: RequestHistoryQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    tenant_id: str | Unset = UNSET,
    user_id: str | Unset = UNSET,
    credential_id: str | Unset = UNSET,
    principal: str | Unset = UNSET,
    method: str | Unset = UNSET,
    route: str | Unset = UNSET,
    status_code: int | Unset = UNSET,
    is_success: bool | Unset = UNSET,
    from_utc: datetime.datetime | Unset = UNSET,
    to_utc: datetime.datetime | Unset = UNSET,
    bucket_minutes: int | Unset = UNSET,
    success_only: bool | Unset = UNSET,
) -> EnumerationResultOfRequestHistoryEntry:
    """Enumerate request-history entries

     One page of request-history entries scoped to the authenticated caller. The JSON body
    (RequestHistoryQuery) carries the filters, MaxResults (1 to 1000, default 25), Skip and
    ContinuationToken; querystring values override it.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        tenant_id (str | Unset): Tenant filter for a global administrator
        user_id (str | Unset): Owner filter for an administrator
        credential_id (str | Unset): Filter: credentialId
        principal (str | Unset): Filter: principal
        method (str | Unset): Filter: method
        route (str | Unset): Filter: route
        status_code (int | Unset): Filter: statusCode
        is_success (bool | Unset): Filter: isSuccess
        from_utc (datetime.datetime | Unset): Filter: fromUtc
        to_utc (datetime.datetime | Unset): Filter: toUtc
        bucket_minutes (int | Unset): Filter: bucketMinutes
        success_only (bool | Unset): Another name for isSuccess
        body (RequestHistoryQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            tenant_id=tenant_id,
            user_id=user_id,
            credential_id=credential_id,
            principal=principal,
            method=method,
            route=route,
            status_code=status_code,
            is_success=is_success,
            from_utc=from_utc,
            to_utc=to_utc,
            bucket_minutes=bucket_minutes,
            success_only=success_only,
        ),
        _parse_response,
    )
