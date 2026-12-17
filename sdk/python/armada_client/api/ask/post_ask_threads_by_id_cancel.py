from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.ask_turn_cancel_result import AskTurnCancelResult


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/ask/threads/{id}/cancel".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> AskTurnCancelResult:
    if response.status_code == 200:
        response_200 = AskTurnCancelResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> AskTurnCancelResult:
    """Stop the running turn

     Stops the captain turn running in the thread. 409 when no turn is running.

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
) -> AskTurnCancelResult:
    """Stop the running turn

     Stops the captain turn running in the thread. 409 when no turn is running.

    Args:
        id (str): Thread ID (ath_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
