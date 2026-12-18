from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.outbound_allowed_networks import OutboundAllowedNetworks
from ...models.outbound_allowed_networks_request import OutboundAllowedNetworksRequest


def _get_kwargs(
    *,
    body: OutboundAllowedNetworksRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/outbound/allowed-networks",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> OutboundAllowedNetworks:
    if response.status_code == 200:
        response_200 = OutboundAllowedNetworks.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: OutboundAllowedNetworksRequest,
) -> OutboundAllowedNetworks:
    """Set the allowed private networks

     Tenant admins. Replaces the tenant's list of addresses (10.0.0.5, ::1) and CIDR ranges (10.1.0.0/16)
    the Admiral may reach although they are loopback, private or link-local. Host names are not
    accepted. An empty list allows none. Refused through the remote-access Proxy.

    Args:
        body (OutboundAllowedNetworksRequest):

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
    body: OutboundAllowedNetworksRequest,
) -> OutboundAllowedNetworks:
    """Set the allowed private networks

     Tenant admins. Replaces the tenant's list of addresses (10.0.0.5, ::1) and CIDR ranges (10.1.0.0/16)
    the Admiral may reach although they are loopback, private or link-local. Host names are not
    accepted. An empty list allows none. Refused through the remote-access Proxy.

    Args:
        body (OutboundAllowedNetworksRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
