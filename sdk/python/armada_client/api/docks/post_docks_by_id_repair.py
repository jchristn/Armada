from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.dock_operation_result import DockOperationResult


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/docks/{id}/repair".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> DockOperationResult:
    if response.status_code == 200:
        response_200 = DockOperationResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> DockOperationResult:
    """Repair a dock worktree

     Runs git worktree repair on the dock's worktree to fix a corrupted or relocated registration. Non-
    destructive: no work is removed.

    Args:
        id (str): Dock ID (dck_ prefix)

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
) -> DockOperationResult:
    """Repair a dock worktree

     Runs git worktree repair on the dock's worktree to fix a corrupted or relocated registration. Non-
    destructive: no work is removed.

    Args:
        id (str): Dock ID (dck_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
