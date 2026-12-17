from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.who_am_i_result import WhoAmIResult


def _get_kwargs() -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/whoami",
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> WhoAmIResult:
    if response.status_code == 200:
        response_200 = WhoAmIResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
) -> WhoAmIResult:
    """Get current identity"""

    return client.call(_get_kwargs(), _parse_response)


async def asyncio(
    *,
    client: ArmadaClient,
) -> WhoAmIResult:
    """Get current identity"""

    return await client.call_async(_get_kwargs(), _parse_response)
