from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.ask_thread import AskThread
from ...models.ask_thread_create_request import AskThreadCreateRequest
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: AskThreadCreateRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/ask/threads",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> AskThread:
    if response.status_code == 201:
        response_201 = AskThread.from_dict(response.json())

        return response_201

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: AskThreadCreateRequest | Unset = UNSET,
) -> AskThread:
    """Create an Ask Armada thread

     Creates a private conversation owned by the caller. The title defaults to "New conversation" and is
    replaced by the first message. HarborId (a Harbor in the caller's tenant) runs every turn on that
    Harbor's machine; WorkingDirectory (at most 1024 characters, a leading ~ is that machine's home
    directory) is the folder the captain runs in. Returns 400 for an unknown Harbor or a directory that
    is too long.

    Args:
        body (AskThreadCreateRequest | Unset):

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
    body: AskThreadCreateRequest | Unset = UNSET,
) -> AskThread:
    """Create an Ask Armada thread

     Creates a private conversation owned by the caller. The title defaults to "New conversation" and is
    replaced by the first message. HarborId (a Harbor in the caller's tenant) runs every turn on that
    Harbor's machine; WorkingDirectory (at most 1024 characters, a leading ~ is that machine's home
    directory) is the folder the captain runs in. Returns 400 for an unknown Harbor or a directory that
    is too long.

    Args:
        body (AskThreadCreateRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
