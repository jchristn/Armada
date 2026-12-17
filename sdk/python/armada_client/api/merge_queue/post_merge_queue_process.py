from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.operation_status import OperationStatus


def _get_kwargs() -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/merge-queue/process",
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
    """Process the merge queue

     Triggers processing of all queued entries: creates integration branches, runs tests, and lands
    passing batches.

    """

    return client.call(_get_kwargs(), _parse_response)


async def asyncio(
    *,
    client: ArmadaClient,
) -> OperationStatus:
    """Process the merge queue

     Triggers processing of all queued entries: creates integration branches, runs tests, and lands
    passing batches.

    """

    return await client.call_async(_get_kwargs(), _parse_response)
