from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.server_rebuild_request import ServerRebuildRequest
from ...models.server_rebuild_status import ServerRebuildStatus
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: ServerRebuildRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/server/rebuild",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> ServerRebuildStatus:
    if response.status_code == 200:
        response_200 = ServerRebuildStatus.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: ServerRebuildRequest | Unset = UNSET,
) -> ServerRebuildStatus:
    """[Experimental] Rebuild the Admiral server

     Publishes the Armada source into a new slot from a detached worktree at the chosen ref, backs up the
    database, flips the slot pointer, and cuts over to the new build. Returns the initial rebuild
    status; poll GET /api/v1/server/rebuild/status for progress.

    Args:
        body (ServerRebuildRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: ServerRebuildRequest | Unset = UNSET,
) -> ServerRebuildStatus:
    """[Experimental] Rebuild the Admiral server

     Publishes the Armada source into a new slot from a detached worktree at the chosen ref, backs up the
    database, flips the slot pointer, and cuts over to the new build. Returns the initial rebuild
    status; poll GET /api/v1/server/rebuild/status for progress.

    Args:
        body (ServerRebuildRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
