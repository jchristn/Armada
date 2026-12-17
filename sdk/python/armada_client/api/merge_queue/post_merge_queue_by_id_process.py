from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.merge_entry import MergeEntry


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/merge-queue/{id}/process".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> MergeEntry:
    if response.status_code == 200:
        response_200 = MergeEntry.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> MergeEntry:
    """Process a single merge queue entry

     Processes a single merge queue entry by ID: creates integration branch, runs tests, and lands if
    passing.

    Args:
        id (str): Merge entry ID (mrg_ prefix)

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
) -> MergeEntry:
    """Process a single merge queue entry

     Processes a single merge queue entry by ID: creates integration branch, runs tests, and lands if
    passing.

    Args:
        id (str): Merge entry ID (mrg_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
