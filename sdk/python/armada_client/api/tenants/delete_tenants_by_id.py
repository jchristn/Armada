from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.success_result import SuccessResult
from ...models.tenant_purge_receipt import TenantPurgeReceipt
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    purge: bool | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["purge"] = purge

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "delete",
        "url": "/api/v1/tenants/{id}".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> SuccessResult | TenantPurgeReceipt:
    if response.status_code == 200:

        def _parse_response_200(data: object) -> SuccessResult | TenantPurgeReceipt:
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                response_200_type_0 = SuccessResult.from_dict(data)

                return response_200_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            if not isinstance(data, dict):
                raise TypeError()
            response_200_type_1 = TenantPurgeReceipt.from_dict(data)

            return response_200_type_1

        response_200 = _parse_response_200(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    purge: bool | Unset = UNSET,
) -> SuccessResult | TenantPurgeReceipt:
    """Delete tenant (admin only)

     Deletes the tenant and its entities. With purge=true (2.0.0) also removes every remaining row with
    the tenant's id from every table, its exports and its mission and captain log files, and returns a
    TenantPurgeReceipt of counts.

    Args:
        id (str): Tenant ID (ten_ prefix)
        purge (bool | Unset): true to purge every row and file of the tenant

    """

    return client.call(
        _get_kwargs(
            id=id,
            purge=purge,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    purge: bool | Unset = UNSET,
) -> SuccessResult | TenantPurgeReceipt:
    """Delete tenant (admin only)

     Deletes the tenant and its entities. With purge=true (2.0.0) also removes every remaining row with
    the tenant's id from every table, its exports and its mission and captain log files, and returns a
    TenantPurgeReceipt of counts.

    Args:
        id (str): Tenant ID (ten_ prefix)
        purge (bool | Unset): true to purge every row and file of the tenant

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            purge=purge,
        ),
        _parse_response,
    )
