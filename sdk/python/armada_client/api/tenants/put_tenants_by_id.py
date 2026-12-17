from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.tenant_metadata import TenantMetadata
from ...models.tenant_metadata_input import TenantMetadataInput


def _get_kwargs(
    id: str,
    *,
    body: TenantMetadataInput,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/tenants/{id}".format(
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
    body: TenantMetadataInput,
) -> TenantMetadata:
    """Update tenant (admin only)

    Args:
        id (str): Tenant ID (ten_ prefix)
        body (TenantMetadataInput):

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
    body: TenantMetadataInput,
) -> TenantMetadata:
    """Update tenant (admin only)

    Args:
        id (str): Tenant ID (ten_ prefix)
        body (TenantMetadataInput):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
