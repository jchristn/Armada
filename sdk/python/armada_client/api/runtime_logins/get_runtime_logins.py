import datetime
from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_runtime_login import EnumerationResultOfRuntimeLogin
from ...models.get_runtime_logins_order import GetRuntimeLoginsOrder
from ...types import UNSET, Unset
from ...wire import utc_text


def _get_kwargs(
    *,
    runtime: str | Unset = UNSET,
    harbor_id: str | Unset = UNSET,
    admiral_host_only: bool | Unset = UNSET,
    status: str | Unset = UNSET,
    name: str | Unset = UNSET,
    account_email: str | Unset = UNSET,
    active: bool | Unset = UNSET,
    sort_by: str | Unset = UNSET,
    include_usage: bool | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    order: GetRuntimeLoginsOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["runtime"] = runtime

    params["harborId"] = harbor_id

    params["admiralHostOnly"] = admiral_host_only

    params["status"] = status

    params["name"] = name

    params["accountEmail"] = account_email

    params["active"] = active

    params["sortBy"] = sort_by

    params["includeUsage"] = include_usage

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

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

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/runtime-logins",
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfRuntimeLogin:
    if response.status_code == 200:
        response_200 = EnumerationResultOfRuntimeLogin.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    runtime: str | Unset = UNSET,
    harbor_id: str | Unset = UNSET,
    admiral_host_only: bool | Unset = UNSET,
    status: str | Unset = UNSET,
    name: str | Unset = UNSET,
    account_email: str | Unset = UNSET,
    active: bool | Unset = UNSET,
    sort_by: str | Unset = UNSET,
    include_usage: bool | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    order: GetRuntimeLoginsOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfRuntimeLogin:
    """List runtime logins

     One page of the vendor accounts Armada can run captains as, in the caller's tenant (a global
    administrator sees every tenant). Filters: runtime, harborId, admiralHostOnly, status (login
    status), name (contains), accountEmail (equals), active, sortBy (CreatedUtc, Name, LastVerifiedUtc,
    LoginExpiresUtc with unknown expiry last, or Usage: binding window percent used with unknown usage
    last) and order (the direction). includeUsage=true adds Usage to each row: FiveHourUsedPercent,
    FiveHourResetsUtc, WeeklyUsedPercent, WeeklyResetsUtc, RemainingPercent, Band, ObservedUtc, Stale,
    Status and SnapshotCount. Account emails follow RuntimeLogins.IdentityDisplay; API keys are never
    returned, only HasApiKey and ApiKeyPreview. Each row carries HostName (the Harbor name, or Admiral).

    Args:
        runtime (str | Unset): Only logins for this runtime
        harbor_id (str | Unset): Only logins on this Harbor
        admiral_host_only (bool | Unset): Only logins on the Admiral host (true or false)
        status (str | Unset): Login status: Unverified, SignedIn, SignedOut, Expired, Unreachable,
            Error
        name (str | Unset): Name contains, without regard to case
        account_email (str | Unset): Account email equals, without regard to case
        active (bool | Unset): Only active (true) or inactive (false) logins
        sort_by (str | Unset): CreatedUtc (default), Name, LastVerifiedUtc, LoginExpiresUtc or
            Usage; order sets the direction and unknown expiry or usage sorts last
        include_usage (bool | Unset): true adds each login's compact usage summary (Usage)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        order (GetRuntimeLoginsOrder | Unset): CreatedDescending (default) or CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)

    """

    return client.call(
        _get_kwargs(
            runtime=runtime,
            harbor_id=harbor_id,
            admiral_host_only=admiral_host_only,
            status=status,
            name=name,
            account_email=account_email,
            active=active,
            sort_by=sort_by,
            include_usage=include_usage,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            order=order,
            created_after=created_after,
            created_before=created_before,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    runtime: str | Unset = UNSET,
    harbor_id: str | Unset = UNSET,
    admiral_host_only: bool | Unset = UNSET,
    status: str | Unset = UNSET,
    name: str | Unset = UNSET,
    account_email: str | Unset = UNSET,
    active: bool | Unset = UNSET,
    sort_by: str | Unset = UNSET,
    include_usage: bool | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    order: GetRuntimeLoginsOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfRuntimeLogin:
    """List runtime logins

     One page of the vendor accounts Armada can run captains as, in the caller's tenant (a global
    administrator sees every tenant). Filters: runtime, harborId, admiralHostOnly, status (login
    status), name (contains), accountEmail (equals), active, sortBy (CreatedUtc, Name, LastVerifiedUtc,
    LoginExpiresUtc with unknown expiry last, or Usage: binding window percent used with unknown usage
    last) and order (the direction). includeUsage=true adds Usage to each row: FiveHourUsedPercent,
    FiveHourResetsUtc, WeeklyUsedPercent, WeeklyResetsUtc, RemainingPercent, Band, ObservedUtc, Stale,
    Status and SnapshotCount. Account emails follow RuntimeLogins.IdentityDisplay; API keys are never
    returned, only HasApiKey and ApiKeyPreview. Each row carries HostName (the Harbor name, or Admiral).

    Args:
        runtime (str | Unset): Only logins for this runtime
        harbor_id (str | Unset): Only logins on this Harbor
        admiral_host_only (bool | Unset): Only logins on the Admiral host (true or false)
        status (str | Unset): Login status: Unverified, SignedIn, SignedOut, Expired, Unreachable,
            Error
        name (str | Unset): Name contains, without regard to case
        account_email (str | Unset): Account email equals, without regard to case
        active (bool | Unset): Only active (true) or inactive (false) logins
        sort_by (str | Unset): CreatedUtc (default), Name, LastVerifiedUtc, LoginExpiresUtc or
            Usage; order sets the direction and unknown expiry or usage sorts last
        include_usage (bool | Unset): true adds each login's compact usage summary (Usage)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        order (GetRuntimeLoginsOrder | Unset): CreatedDescending (default) or CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)

    """

    return await client.call_async(
        _get_kwargs(
            runtime=runtime,
            harbor_id=harbor_id,
            admiral_host_only=admiral_host_only,
            status=status,
            name=name,
            account_email=account_email,
            active=active,
            sort_by=sort_by,
            include_usage=include_usage,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            order=order,
            created_after=created_after,
            created_before=created_before,
        ),
        _parse_response,
    )
