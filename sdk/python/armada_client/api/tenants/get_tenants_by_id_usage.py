from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.tenant_usage_summary import TenantUsageSummary
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    from_utc: str | Unset = UNSET,
    to_utc: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["fromUtc"] = from_utc

    params["toUtc"] = to_utc

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/tenants/{id}/usage".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> TenantUsageSummary:
    if response.status_code == 200:
        response_200 = TenantUsageSummary.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    from_utc: str | Unset = UNSET,
    to_utc: str | Unset = UNSET,
) -> TenantUsageSummary:
    """Get tenant usage

     What the tenant has now (users, captains, Harbors, vessels, fleets, employees, executives) and used
    in [fromUtc, toUtc) (missions, voyages, input and output tokens). The range defaults to the last 30
    days. Global admins, or tenant admins of the tenant.

    Args:
        id (str): Tenant ID (ten_ prefix)
        from_utc (str | Unset): Range start (ISO 8601)
        to_utc (str | Unset): Range end, exclusive (ISO 8601)

    """

    return client.call(
        _get_kwargs(
            id=id,
            from_utc=from_utc,
            to_utc=to_utc,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    from_utc: str | Unset = UNSET,
    to_utc: str | Unset = UNSET,
) -> TenantUsageSummary:
    """Get tenant usage

     What the tenant has now (users, captains, Harbors, vessels, fleets, employees, executives) and used
    in [fromUtc, toUtc) (missions, voyages, input and output tokens). The range defaults to the last 30
    days. Global admins, or tenant admins of the tenant.

    Args:
        id (str): Tenant ID (ten_ prefix)
        from_utc (str | Unset): Range start (ISO 8601)
        to_utc (str | Unset): Range end, exclusive (ISO 8601)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            from_utc=from_utc,
            to_utc=to_utc,
        ),
        _parse_response,
    )
