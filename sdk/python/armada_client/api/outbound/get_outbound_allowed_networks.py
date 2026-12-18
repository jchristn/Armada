from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.outbound_allowed_networks import OutboundAllowedNetworks


def _get_kwargs() -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/outbound/allowed-networks",
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> OutboundAllowedNetworks:
    if response.status_code == 200:
        response_200 = OutboundAllowedNetworks.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
) -> OutboundAllowedNetworks:
    """List the allowed private networks

     Tenant admins. The loopback, private and link-local addresses and ranges the Admiral may reach for
    this tenant: an Agent Card fetch, an A2A push, a notification endpoint, a tool server, a registry
    probe. Everything else of that kind is refused (OutboundUrlRefused). A hosted Admiral keeps the list
    and never applies it.

    """

    return client.call(_get_kwargs(), _parse_response)


async def asyncio(
    *,
    client: ArmadaClient,
) -> OutboundAllowedNetworks:
    """List the allowed private networks

     Tenant admins. The loopback, private and link-local addresses and ranges the Admiral may reach for
    this tenant: an Agent Card fetch, an A2A push, a notification endpoint, a tool server, a registry
    probe. Everything else of that kind is refused (OutboundUrlRefused). A hosted Admiral keeps the list
    and never applies it.

    """

    return await client.call_async(_get_kwargs(), _parse_response)
