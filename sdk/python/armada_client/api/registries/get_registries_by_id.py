from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.package_registry import PackageRegistry


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/registries/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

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
) -> PackageRegistry:
    """Get a registry

     A registry, its packages, and how its key stands: when it ends, whether the registry refused it the
    last time, the page where the registry issues a new one, and the releases it holds up.

    Args:
        id (str): Registry ID (reg_ prefix)

    """

    return client.call(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
) -> PackageRegistry:
    """Get a registry

     A registry, its packages, and how its key stands: when it ends, whether the registry refused it the
    last time, the page where the registry issues a new one, and the releases it holds up.

    Args:
        id (str): Registry ID (reg_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
