from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.merge_entry import MergeEntry
from ...models.merge_entry_input import MergeEntryInput


def _get_kwargs(
    *,
    body: MergeEntryInput,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/merge-queue",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> MergeEntry:
    if response.status_code == 201:
        response_201 = MergeEntry.from_dict(response.json())

        return response_201

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: MergeEntryInput,
) -> MergeEntry:
    """Enqueue a branch for merge

     Adds a branch to the merge queue for testing and merging into the target branch.

    Args:
        body (MergeEntryInput):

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
    body: MergeEntryInput,
) -> MergeEntry:
    """Enqueue a branch for merge

     Adds a branch to the merge queue for testing and merging into the target branch.

    Args:
        body (MergeEntryInput):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
