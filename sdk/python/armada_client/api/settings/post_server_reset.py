from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.server_reset_result import ServerResetResult


def _get_kwargs() -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/server/reset",
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> ServerResetResult:
    if response.status_code == 200:
        response_200 = ServerResetResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
) -> ServerResetResult:
    """Factory reset

    Deletes database, logs, docks, and repos directories. Preserves settings file.

    """

    return client.call(_get_kwargs(), _parse_response)


async def asyncio(
    *,
    client: ArmadaClient,
) -> ServerResetResult:
    """Factory reset

    Deletes database, logs, docks, and repos directories. Preserves settings file.

    """

    return await client.call_async(_get_kwargs(), _parse_response)
