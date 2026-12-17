from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_query import EnumerationQuery
from ...models.enumeration_result_of_tenant_metadata import EnumerationResultOfTenantMetadata
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: EnumerationQuery | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/tenants/enumerate",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfTenantMetadata:
    if response.status_code == 200:
        response_200 = EnumerationResultOfTenantMetadata.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
) -> EnumerationResultOfTenantMetadata:
    """Enumerate tenants (admin only)

     One page of tenants (the system tenant excluded). Paging comes from the JSON body (EnumerationQuery)
    or the querystring (maxResults 1 to 1000, default 10, skip, continuationToken).

    Args:
        body (EnumerationQuery | Unset):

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
    body: EnumerationQuery | Unset = UNSET,
) -> EnumerationResultOfTenantMetadata:
    """Enumerate tenants (admin only)

     One page of tenants (the system tenant excluded). Paging comes from the JSON body (EnumerationQuery)
    or the querystring (maxResults 1 to 1000, default 10, skip, continuationToken).

    Args:
        body (EnumerationQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
