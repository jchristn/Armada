from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_query import EnumerationQuery
from ...models.enumeration_result_of_tenant_export import EnumerationResultOfTenantExport


def _get_kwargs(
    id: str,
    *,
    body: EnumerationQuery,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/tenants/{id}/exports/enumerate".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfTenantExport:
    if response.status_code == 200:
        response_200 = EnumerationResultOfTenantExport.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: EnumerationQuery,
) -> EnumerationResultOfTenantExport:
    """Enumerate tenant data exports

    Args:
        id (str): Tenant ID (ten_ prefix)
        body (EnumerationQuery):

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
    body: EnumerationQuery,
) -> EnumerationResultOfTenantExport:
    """Enumerate tenant data exports

    Args:
        id (str): Tenant ID (ten_ prefix)
        body (EnumerationQuery):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
