from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.server_health import ServerHealth


def _get_kwargs() -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/status/health",
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> ServerHealth:
    if response.status_code == 200:
        response_200 = ServerHealth.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
) -> ServerHealth:
    """Health check

    Returns health status. Does not require authentication.

    """

    return client.call(_get_kwargs(), _parse_response)


async def asyncio(
    *,
    client: ArmadaClient,
) -> ServerHealth:
    """Health check

    Returns health status. Does not require authentication.

    """

    return await client.call_async(_get_kwargs(), _parse_response)
