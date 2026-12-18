import datetime
from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_runtime_login import EnumerationResultOfRuntimeLogin
from ...models.post_runtime_logins_enumerate_order import PostRuntimeLoginsEnumerateOrder
from ...models.post_runtime_logins_enumerate_runtime import PostRuntimeLoginsEnumerateRuntime
from ...models.post_runtime_logins_enumerate_sort_by import PostRuntimeLoginsEnumerateSortBy
from ...models.runtime_login_enumerate_request import RuntimeLoginEnumerateRequest
from ...types import UNSET, Unset
from ...wire import utc_text


def _get_kwargs(
    *,
    body: RuntimeLoginEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    runtime: PostRuntimeLoginsEnumerateRuntime | Unset = UNSET,
    harbor_id: str | Unset = UNSET,
    admiral_host_only: bool | Unset = UNSET,
    name: str | Unset = UNSET,
    account_email: str | Unset = UNSET,
    active: bool | Unset = UNSET,
    sort_by: PostRuntimeLoginsEnumerateSortBy | Unset = UNSET,
    include_usage: bool | Unset = UNSET,
    order: PostRuntimeLoginsEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
    status: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    json_runtime: str | Unset = UNSET
    if not isinstance(runtime, Unset):
        json_runtime = runtime.value

    params["runtime"] = json_runtime

    params["harborId"] = harbor_id

    params["admiralHostOnly"] = admiral_host_only

    params["name"] = name

    params["accountEmail"] = account_email

    params["active"] = active

    json_sort_by: str | Unset = UNSET
    if not isinstance(sort_by, Unset):
        json_sort_by = sort_by.value

    params["sortBy"] = json_sort_by

    params["includeUsage"] = include_usage

    json_order: str | Unset = UNSET
    if not isinstance(order, Unset):
        json_order = order.value

    params["order"] = json_order

    json_created_after: str | Unset = UNSET
    if not isinstance(created_after, Unset):
        json_created_after = utc_text(created_after)
    params["createdAfter"] = json_created_after

    json_created_before: str | Unset = UNSET
    if not isinstance(created_before, Unset):
        json_created_before = utc_text(created_before)
    params["createdBefore"] = json_created_before

    params["status"] = status

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/runtime-logins/enumerate",
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfRuntimeLogin:
    if response.status_code == 200:
        response_200 = EnumerationResultOfRuntimeLogin.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: RuntimeLoginEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    runtime: PostRuntimeLoginsEnumerateRuntime | Unset = UNSET,
    harbor_id: str | Unset = UNSET,
    admiral_host_only: bool | Unset = UNSET,
    name: str | Unset = UNSET,
    account_email: str | Unset = UNSET,
    active: bool | Unset = UNSET,
    sort_by: PostRuntimeLoginsEnumerateSortBy | Unset = UNSET,
    include_usage: bool | Unset = UNSET,
    order: PostRuntimeLoginsEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
    status: str | Unset = UNSET,
) -> EnumerationResultOfRuntimeLogin:
    """Enumerate runtime logins

     Paginated, filtered enumeration of runtime logins. The body is the shared EnumerationQuery
    (MaxResults 1 to 1000 default 10, Skip, ContinuationToken, Order, CreatedAfter, CreatedBefore,
    Status) plus Runtime, HarborId, AdmiralHostOnly, Name, AccountEmail, Active, SortBy (CreatedUtc,
    Name, LastVerifiedUtc, LoginExpiresUtc or Usage) and IncludeUsage (adds each row's compact usage
    summary, Usage). Querystring values override the body.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        runtime (PostRuntimeLoginsEnumerateRuntime | Unset): Filter: runtime
        harbor_id (str | Unset): Filter: harborId
        admiral_host_only (bool | Unset): Filter: admiralHostOnly
        name (str | Unset): Filter: name
        account_email (str | Unset): Filter: accountEmail
        active (bool | Unset): Filter: active
        sort_by (PostRuntimeLoginsEnumerateSortBy | Unset): Filter: sortBy
        include_usage (bool | Unset): Filter: includeUsage
        order (PostRuntimeLoginsEnumerateOrder | Unset): CreatedDescending (default) or
            CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        status (str | Unset): Filter: status
        body (RuntimeLoginEnumerateRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            runtime=runtime,
            harbor_id=harbor_id,
            admiral_host_only=admiral_host_only,
            name=name,
            account_email=account_email,
            active=active,
            sort_by=sort_by,
            include_usage=include_usage,
            order=order,
            created_after=created_after,
            created_before=created_before,
            status=status,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: RuntimeLoginEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    runtime: PostRuntimeLoginsEnumerateRuntime | Unset = UNSET,
    harbor_id: str | Unset = UNSET,
    admiral_host_only: bool | Unset = UNSET,
    name: str | Unset = UNSET,
    account_email: str | Unset = UNSET,
    active: bool | Unset = UNSET,
    sort_by: PostRuntimeLoginsEnumerateSortBy | Unset = UNSET,
    include_usage: bool | Unset = UNSET,
    order: PostRuntimeLoginsEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
    status: str | Unset = UNSET,
) -> EnumerationResultOfRuntimeLogin:
    """Enumerate runtime logins

     Paginated, filtered enumeration of runtime logins. The body is the shared EnumerationQuery
    (MaxResults 1 to 1000 default 10, Skip, ContinuationToken, Order, CreatedAfter, CreatedBefore,
    Status) plus Runtime, HarborId, AdmiralHostOnly, Name, AccountEmail, Active, SortBy (CreatedUtc,
    Name, LastVerifiedUtc, LoginExpiresUtc or Usage) and IncludeUsage (adds each row's compact usage
    summary, Usage). Querystring values override the body.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        runtime (PostRuntimeLoginsEnumerateRuntime | Unset): Filter: runtime
        harbor_id (str | Unset): Filter: harborId
        admiral_host_only (bool | Unset): Filter: admiralHostOnly
        name (str | Unset): Filter: name
        account_email (str | Unset): Filter: accountEmail
        active (bool | Unset): Filter: active
        sort_by (PostRuntimeLoginsEnumerateSortBy | Unset): Filter: sortBy
        include_usage (bool | Unset): Filter: includeUsage
        order (PostRuntimeLoginsEnumerateOrder | Unset): CreatedDescending (default) or
            CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        status (str | Unset): Filter: status
        body (RuntimeLoginEnumerateRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            runtime=runtime,
            harbor_id=harbor_id,
            admiral_host_only=admiral_host_only,
            name=name,
            account_email=account_email,
            active=active,
            sort_by=sort_by,
            include_usage=include_usage,
            order=order,
            created_after=created_after,
            created_before=created_before,
            status=status,
        ),
        _parse_response,
    )
