from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.ask_thread_enumerate_request import AskThreadEnumerateRequest
from ...models.enumeration_result_of_ask_thread import EnumerationResultOfAskThread
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: AskThreadEnumerateRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/ask/threads/enumerate",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfAskThread:
    if response.status_code == 200:
        response_200 = EnumerationResultOfAskThread.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: AskThreadEnumerateRequest | Unset = UNSET,
) -> EnumerationResultOfAskThread:
    """Enumerate my Ask Armada threads

     Returns the caller's threads, pinned first, then by most recent activity. Archived threads are
    excluded unless IncludeArchived is true.

    Args:
        body (AskThreadEnumerateRequest | Unset):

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
    body: AskThreadEnumerateRequest | Unset = UNSET,
) -> EnumerationResultOfAskThread:
    """Enumerate my Ask Armada threads

     Returns the caller's threads, pinned first, then by most recent activity. Archived threads are
    excluded unless IncludeArchived is true.

    Args:
        body (AskThreadEnumerateRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
