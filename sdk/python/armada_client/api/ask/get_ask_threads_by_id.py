from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.ask_thread_detail import AskThreadDetail


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/ask/threads/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> AskThreadDetail:
    if response.status_code == 200:
        response_200 = AskThreadDetail.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> AskThreadDetail:
    """Read an Ask Armada thread

     Returns the thread with TrackedWorkCount, PendingProposalCount, PendingCliPermissionCount, and the
    running turn's progress (ActiveTurn, with ToolCallCount). The collections are paged: POST
    .../work/enumerate, .../proposals/enumerate, .../turn/tool-calls/enumerate, and POST /api/v1/cli-
    permissions/requests/enumerate with threadId.

    Args:
        id (str): Thread ID (ath_ prefix)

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
) -> AskThreadDetail:
    """Read an Ask Armada thread

     Returns the thread with TrackedWorkCount, PendingProposalCount, PendingCliPermissionCount, and the
    running turn's progress (ActiveTurn, with ToolCallCount). The collections are paged: POST
    .../work/enumerate, .../proposals/enumerate, .../turn/tool-calls/enumerate, and POST /api/v1/cli-
    permissions/requests/enumerate with threadId.

    Args:
        id (str): Thread ID (ath_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
