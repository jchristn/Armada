from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.operation_status import OperationStatus


def _get_kwargs() -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/server/restart",
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> OperationStatus:
    if response.status_code == 200:
        response_200 = OperationStatus.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
) -> OperationStatus:
    """Restart the Admiral server

     Launches a replacement Admiral process that waits for this instance to exit, then gracefully stops
    this instance so the replacement can bind the listening port.

    """

    return client.call(_get_kwargs(), _parse_response)


async def asyncio(
    *,
    client: ArmadaClient,
) -> OperationStatus:
    """Restart the Admiral server

     Launches a replacement Admiral process that waits for this instance to exit, then gracefully stops
    this instance so the replacement can bind the listening port.

    """

    return await client.call_async(_get_kwargs(), _parse_response)
