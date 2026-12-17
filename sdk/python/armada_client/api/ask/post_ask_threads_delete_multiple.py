from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.ask_thread_delete_multiple_result import AskThreadDeleteMultipleResult
from ...models.delete_multiple_request import DeleteMultipleRequest


def _get_kwargs(
    *,
    body: DeleteMultipleRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/ask/threads/delete/multiple",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> AskThreadDeleteMultipleResult:
    if response.status_code == 200:
        response_200 = AskThreadDeleteMultipleResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: DeleteMultipleRequest,
) -> AskThreadDeleteMultipleResult:
    """Delete multiple Ask Armada threads

     Deletes up to 1000 of the caller's threads in one call (more is 400 CollectionLimitExceeded),
    cancelling any running turn first. Threads owned by another user, or unknown IDs, are skipped with a
    reason. Returns the deleted IDs and the skipped IDs with their reasons, both bounded by the request.
    The work a thread started is untouched.

    Args:
        body (DeleteMultipleRequest):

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
    body: DeleteMultipleRequest,
) -> AskThreadDeleteMultipleResult:
    """Delete multiple Ask Armada threads

     Deletes up to 1000 of the caller's threads in one call (more is 400 CollectionLimitExceeded),
    cancelling any running turn first. Threads owned by another user, or unknown IDs, are skipped with a
    reason. Returns the deleted IDs and the skipped IDs with their reasons, both bounded by the request.
    The work a thread started is untouched.

    Args:
        body (DeleteMultipleRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
