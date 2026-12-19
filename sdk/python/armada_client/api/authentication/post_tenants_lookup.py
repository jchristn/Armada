from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.tenant_lookup_request import TenantLookupRequest
from ...models.tenant_lookup_result import TenantLookupResult
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: TenantLookupRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/tenants/lookup",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> TenantLookupResult:
    if response.status_code == 200:
        response_200 = TenantLookupResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: TenantLookupRequest | Unset = UNSET,
) -> TenantLookupResult:
    """Look up tenants by email

     Unauthenticated and rate-limited. Returns one page of the active tenants in which a user with the
    email exists, ordered by tenant name then id, with ContinuationToken and TotalRecords. An email
    without an account is answered with the default tenant, so the answer does not tell whether the
    email exists. Paging comes from the body (MaxResults 1 to 1000, default 10, Skip or
    ContinuationToken) or the querystring, which overrides it.

    Args:
        body (TenantLookupRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: TenantLookupRequest | Unset = UNSET,
) -> TenantLookupResult:
    """Look up tenants by email

     Unauthenticated and rate-limited. Returns one page of the active tenants in which a user with the
    email exists, ordered by tenant name then id, with ContinuationToken and TotalRecords. An email
    without an account is answered with the default tenant, so the answer does not tell whether the
    email exists. Paging comes from the body (MaxResults 1 to 1000, default 10, Skip or
    ContinuationToken) or the querystring, which overrides it.

    Args:
        body (TenantLookupRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
