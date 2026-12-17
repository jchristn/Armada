from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.black_box_storage_status import BlackBoxStorageStatus


def _get_kwargs() -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/blackbox/storage",
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> BlackBoxStorageStatus:
    if response.status_code == 200:
        response_200 = BlackBoxStorageStatus.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
) -> BlackBoxStorageStatus:
    """Get black box storage status

     The configured storage target, its health check, whether writes fall back to the database, and bytes
    per target. Global admins only.

    """

    return client.call(_get_kwargs(), _parse_response)


async def asyncio(
    *,
    client: ArmadaClient,
) -> BlackBoxStorageStatus:
    """Get black box storage status

     The configured storage target, its health check, whether writes fall back to the database, and bytes
    per target. Global admins only.

    """

    return await client.call_async(_get_kwargs(), _parse_response)
