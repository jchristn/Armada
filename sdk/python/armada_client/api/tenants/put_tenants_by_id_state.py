from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.tenant_metadata import TenantMetadata
from ...models.tenant_state_request import TenantStateRequest


def _get_kwargs(
    id: str,
    *,
    body: TenantStateRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/tenants/{id}/state".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> TenantMetadata:
    if response.status_code == 200:
        response_200 = TenantMetadata.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: TenantStateRequest,
) -> TenantMetadata:
    """Set tenant state (admin only)

     Sets a tenant's lifecycle state: Active, Suspended (sign-in, tokens, dispatch and Harbor links
    refused; data kept) or PendingDeletion (as Suspended, purged after DeletionScheduledUtc, which is
    required and in the future). A protected tenant cannot leave Active. Records a tenant.state_changed
    event.

    Args:
        id (str): Tenant ID (ten_ prefix)
        body (TenantStateRequest):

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
    body: TenantStateRequest,
) -> TenantMetadata:
    """Set tenant state (admin only)

     Sets a tenant's lifecycle state: Active, Suspended (sign-in, tokens, dispatch and Harbor links
    refused; data kept) or PendingDeletion (as Suspended, purged after DeletionScheduledUtc, which is
    required and in the future). A protected tenant cannot leave Active. Records a tenant.state_changed
    event.

    Args:
        id (str): Tenant ID (ten_ prefix)
        body (TenantStateRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
