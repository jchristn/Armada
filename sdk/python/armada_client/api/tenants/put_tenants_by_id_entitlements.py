from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.tenant_entitlements import TenantEntitlements
from ...models.tenant_entitlements_input import TenantEntitlementsInput


def _get_kwargs(
    id: str,
    *,
    body: TenantEntitlementsInput,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/tenants/{id}/entitlements".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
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
    body: TenantEntitlementsInput,
) -> TenantEntitlements:
    """Replace tenant entitlements (admin only)

     Replaces the tenant's limits; an omitted limit becomes null (unlimited). Creating a user, captain,
    vessel, employee or executive, or registering a Harbor, over a limit answers 409 with Data.Code
    TenantLimitExceeded; missions over MaxConcurrentMissions wait in Pending.

    Args:
        id (str): Tenant ID (ten_ prefix)
        body (TenantEntitlementsInput):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: TenantEntitlementsInput,
) -> TenantEntitlements:
    """Replace tenant entitlements (admin only)

     Replaces the tenant's limits; an omitted limit becomes null (unlimited). Creating a user, captain,
    vessel, employee or executive, or registering a Harbor, over a limit answers 409 with Data.Code
    TenantLimitExceeded; missions over MaxConcurrentMissions wait in Pending.

    Args:
        id (str): Tenant ID (ten_ prefix)
        body (TenantEntitlementsInput):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
