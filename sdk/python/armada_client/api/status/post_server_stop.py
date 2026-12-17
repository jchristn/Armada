from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.operation_status import OperationStatus


def _get_kwargs() -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/server/stop",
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
    """Stop the Admiral server

    Initiates a graceful shutdown of the Admiral server.

    """

    return client.call(_get_kwargs(), _parse_response)


async def asyncio(
    *,
    client: ArmadaClient,
) -> OperationStatus:
    """Stop the Admiral server

    Initiates a graceful shutdown of the Admiral server.

    """

    return await client.call_async(_get_kwargs(), _parse_response)
