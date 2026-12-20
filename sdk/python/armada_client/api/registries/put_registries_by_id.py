from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.package_registry import PackageRegistry
from ...models.package_registry_input import PackageRegistryInput


def _get_kwargs(
    id: str,
    *,
    body: PackageRegistryInput,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/registries/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> PackageRegistry:
    if response.status_code == 200:
        response_200 = PackageRegistry.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: PackageRegistryInput,
) -> PackageRegistry:
    """Update a registry

     Tenant admins. Replaces the registry and its packages. Its kind never changes, and its address does
    not change while a release publishes there. A new value of the key is stored in the vault and keeps
    every grant; nothing changes here for it but when it ends. The package commands are stored commands.
    Naming a secret, or changing the address or a command of a record that has one, takes a signed-in
    person with an elevation: a token is refused (403 PersonOnly, ElevationRequired or AccountHeld).
    Creating or changing a stored command takes a signed-in person with an elevation, at the Admiral and
    not through the remote-access Proxy: a token is refused (403 PersonOnly, ElevationRequired or
    AccountHeld). Where the command can run on the Admiral's own host, while it holds more than one
    tenant, server admins only (403 AdmiralHostAdminOnly). A change that sets no new command, and
    running a stored command later, are not held.

    Args:
        id (str): Registry ID (reg_ prefix)
        body (PackageRegistryInput):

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
    body: PackageRegistryInput,
) -> PackageRegistry:
    """Update a registry

     Tenant admins. Replaces the registry and its packages. Its kind never changes, and its address does
    not change while a release publishes there. A new value of the key is stored in the vault and keeps
    every grant; nothing changes here for it but when it ends. The package commands are stored commands.
    Naming a secret, or changing the address or a command of a record that has one, takes a signed-in
    person with an elevation: a token is refused (403 PersonOnly, ElevationRequired or AccountHeld).
    Creating or changing a stored command takes a signed-in person with an elevation, at the Admiral and
    not through the remote-access Proxy: a token is refused (403 PersonOnly, ElevationRequired or
    AccountHeld). Where the command can run on the Admiral's own host, while it holds more than one
    tenant, server admins only (403 AdmiralHostAdminOnly). A change that sets no new command, and
    running a stored command later, are not held.

    Args:
        id (str): Registry ID (reg_ prefix)
        body (PackageRegistryInput):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
