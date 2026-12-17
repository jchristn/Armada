from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.ask_thread import AskThread
from ...models.ask_thread_update_request import AskThreadUpdateRequest


def _get_kwargs(
    id: str,
    *,
    body: AskThreadUpdateRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/ask/threads/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> AskThread:
    if response.status_code == 200:
        response_200 = AskThread.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: AskThreadUpdateRequest,
) -> AskThread:
    """Update an Ask Armada thread

     Updates title, captain, auto-approve, pinned, archived, Harbor, or working directory. Absent fields
    are unchanged; CaptainId null clears the captain. HarborId and WorkingDirectory are unchanged when
    null or absent and cleared when empty; an unknown Harbor returns 400.

    Args:
        id (str): Thread ID (ath_ prefix)
        body (AskThreadUpdateRequest):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: AskThreadUpdateRequest,
) -> AskThread:
    """Update an Ask Armada thread

     Updates title, captain, auto-approve, pinned, archived, Harbor, or working directory. Absent fields
    are unchanged; CaptainId null clears the captain. HarborId and WorkingDirectory are unchanged when
    null or absent and cleared when empty; an unknown Harbor returns 400.

    Args:
        id (str): Thread ID (ath_ prefix)
        body (AskThreadUpdateRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
