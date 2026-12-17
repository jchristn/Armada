from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.merge_entry_purge_result import MergeEntryPurgeResult


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "delete",
        "url": "/api/v1/merge-queue/{id}/purge".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> MergeEntryPurgeResult:
    if response.status_code == 200:
        response_200 = MergeEntryPurgeResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> MergeEntryPurgeResult:
    """Purge a single merge queue entry

     Permanently deletes a terminal merge queue entry from the database. Only entries in Landed, Failed,
    or Cancelled status can be purged. This cannot be undone.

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
) -> MergeEntryPurgeResult:
    """Purge a single merge queue entry

     Permanently deletes a terminal merge queue entry from the database. Only entries in Landed, Failed,
    or Cancelled status can be purged. This cannot be undone.

    Args:
        id (str): Merge entry ID (mrg_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
