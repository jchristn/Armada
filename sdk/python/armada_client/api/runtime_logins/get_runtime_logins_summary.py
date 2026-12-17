from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.runtime_login_overview import RuntimeLoginOverview
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    runtime: str | Unset = UNSET,
    harbor_id: str | Unset = UNSET,
    admiral_host_only: bool | Unset = UNSET,
    status: str | Unset = UNSET,
    name: str | Unset = UNSET,
    account_email: str | Unset = UNSET,
    active: bool | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["runtime"] = runtime

    params["harborId"] = harbor_id

    params["admiralHostOnly"] = admiral_host_only

    params["status"] = status

    params["name"] = name

    params["accountEmail"] = account_email

    params["active"] = active

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/runtime-logins/summary",
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> RuntimeLoginOverview:
    if response.status_code == 200:
        response_200 = RuntimeLoginOverview.from_dict(response.json())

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
) -> RuntimeLoginOverview:
    """Summarize runtime logins

     One small read for an at-a-glance view of every login in the caller's tenant (a global administrator
    sees every tenant) that matches the filters, instead of reading every row: Total, Active, SignedIn;
    ByStatus (count per login status), ByRuntime (count and SignedIn per harness) and ByHost (count and
    SignedIn per host, with HostName); AttentionCount and Attention (at most 25 logins that need an
    operator, most urgent first: SignedOut, Expired, Unreachable, Error, RenewalFailing, then Expiring
    within RuntimeLogins.ExpiryWarningDays, each with its Login summary and LoginExpiresUtc); and
    ClosestWeekly and ClosestFiveHour (the active login with the least allowance left in that window,
    with LeftPercent and ResetsUtc, or null when no active login reports the window). Filters are the
    list's (runtime, harborId, admiralHostOnly, status, name, accountEmail, active); paging and sort
    parameters are ignored. Account emails follow RuntimeLogins.IdentityDisplay; never a credential.
    More matching logins than the usage sort limit (default 10,000) is 400.

    Args:
        runtime (str | Unset): Only logins for this runtime
        harbor_id (str | Unset): Only logins on this Harbor
        admiral_host_only (bool | Unset): Only logins on the Admiral host (true or false)
        status (str | Unset): Login status: Unverified, SignedIn, SignedOut, Expired, Unreachable,
            Error
        name (str | Unset): Name contains, without regard to case
        account_email (str | Unset): Account email equals, without regard to case
        active (bool | Unset): Only active (true) or inactive (false) logins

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
) -> RuntimeLoginOverview:
    """Summarize runtime logins

     One small read for an at-a-glance view of every login in the caller's tenant (a global administrator
    sees every tenant) that matches the filters, instead of reading every row: Total, Active, SignedIn;
    ByStatus (count per login status), ByRuntime (count and SignedIn per harness) and ByHost (count and
    SignedIn per host, with HostName); AttentionCount and Attention (at most 25 logins that need an
    operator, most urgent first: SignedOut, Expired, Unreachable, Error, RenewalFailing, then Expiring
    within RuntimeLogins.ExpiryWarningDays, each with its Login summary and LoginExpiresUtc); and
    ClosestWeekly and ClosestFiveHour (the active login with the least allowance left in that window,
    with LeftPercent and ResetsUtc, or null when no active login reports the window). Filters are the
    list's (runtime, harborId, admiralHostOnly, status, name, accountEmail, active); paging and sort
    parameters are ignored. Account emails follow RuntimeLogins.IdentityDisplay; never a credential.
    More matching logins than the usage sort limit (default 10,000) is 400.

    Args:
        runtime (str | Unset): Only logins for this runtime
        harbor_id (str | Unset): Only logins on this Harbor
        admiral_host_only (bool | Unset): Only logins on the Admiral host (true or false)
        status (str | Unset): Login status: Unverified, SignedIn, SignedOut, Expired, Unreachable,
            Error
        name (str | Unset): Name contains, without regard to case
        account_email (str | Unset): Account email equals, without regard to case
        active (bool | Unset): Only active (true) or inactive (false) logins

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
        ),
        _parse_response,
    )
