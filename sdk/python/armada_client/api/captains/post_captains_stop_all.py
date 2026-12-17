from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.operation_status import OperationStatus


def _get_kwargs() -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/captains/stop-all",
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
    """Stop all captains

     Attempts coordinated captain/session stops globally for an admin or within the caller tenant for a
    tenant admin. Returns Conflict if any stop fails instead of reporting all_stopped; unconfirmed
    captain stops retain their assignments.

    """

    return client.call(_get_kwargs(), _parse_response)


async def asyncio(
    *,
    client: ArmadaClient,
) -> OperationStatus:
    """Stop all captains

     Attempts coordinated captain/session stops globally for an admin or within the caller tenant for a
    tenant admin. Returns Conflict if any stop fails instead of reporting all_stopped; unconfirmed
    captain stops retain their assignments.

    """

    return await client.call_async(_get_kwargs(), _parse_response)
