from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.tenant_export import TenantExport


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/tenants/{id}/exports".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> TenantExport:
    if response.status_code == 202:
        response_202 = TenantExport.from_dict(response.json())

        return response_202

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> TenantExport:
    """Start a tenant data export

     Starts writing the tenant's data to a zip (users without password hashes, credentials without
    tokens, fleets, vessels, captains, Harbors, voyages, missions, signals, events, employees,
    pipelines, entitlements, and manifest.json). Returns 202 with the export; one runs per tenant at a
    time. Kept 7 days after it completes. Global admins, or tenant admins of the tenant.

    Args:
        id (str): Tenant ID (ten_ prefix)

    """

    return client.call(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
) -> TenantExport:
    """Start a tenant data export

     Starts writing the tenant's data to a zip (users without password hashes, credentials without
    tokens, fleets, vessels, captains, Harbors, voyages, missions, signals, events, employees,
    pipelines, entitlements, and manifest.json). Returns 202 with the export; one runs per tenant at a
    time. Kept 7 days after it completes. Global admins, or tenant admins of the tenant.

    Args:
        id (str): Tenant ID (ten_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
