from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.server_settings import ServerSettings


def _get_kwargs() -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/settings",
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> ServerSettings:
    if response.status_code == 200:
        response_200 = ServerSettings.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
) -> ServerSettings:
    """Get server settings

    Returns current server settings including ports, agent configuration, and system paths.

    """

    return client.call(_get_kwargs(), _parse_response)


async def asyncio(
    *,
    client: ArmadaClient,
) -> ServerSettings:
    """Get server settings

    Returns current server settings including ports, agent configuration, and system paths.

    """

    return await client.call_async(_get_kwargs(), _parse_response)
