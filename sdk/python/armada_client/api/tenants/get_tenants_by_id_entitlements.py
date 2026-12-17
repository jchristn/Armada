from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.tenant_entitlements import TenantEntitlements


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/tenants/{id}/entitlements".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> TenantEntitlements:
    if response.status_code == 200:
        response_200 = TenantEntitlements.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> TenantEntitlements:
    """Get tenant entitlements

     The tenant's limits. A null limit is unlimited; a tenant with no stored entitlements returns every
    limit null. Global admins, or tenant admins of the tenant.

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
) -> TenantEntitlements:
    """Get tenant entitlements

     The tenant's limits. A null limit is unlimited; a tenant with no stored entitlements returns every
    limit null. Global admins, or tenant admins of the tenant.

    Args:
        id (str): Tenant ID (ten_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
