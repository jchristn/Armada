from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.tenant_export import TenantExport


def _get_kwargs(
    id: str,
    export_id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/tenants/{id}/exports/{export_id}".format(
            id=quote(str(id), safe=""),
            export_id=quote(str(export_id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> TenantExport:
    if response.status_code == 200:
        response_200 = TenantExport.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    export_id: str,
    *,
    client: ArmadaClient,
) -> TenantExport:
    """Get a tenant data export

    Args:
        id (str): Tenant ID (ten_ prefix)
        export_id (str): Export ID (tex_ prefix)

    """

    return client.call(
        _get_kwargs(
            id=id,
            export_id=export_id,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    export_id: str,
    *,
    client: ArmadaClient,
) -> TenantExport:
    """Get a tenant data export

    Args:
        id (str): Tenant ID (ten_ prefix)
        export_id (str): Export ID (tex_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            export_id=export_id,
        ),
        _parse_response,
    )
