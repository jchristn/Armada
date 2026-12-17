from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.merge_queue_purge_result import MergeQueuePurgeResult
from ...models.purge_merge_entries_request import PurgeMergeEntriesRequest


def _get_kwargs(
    *,
    body: PurgeMergeEntriesRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/merge-queue/purge",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> MergeQueuePurgeResult:
    if response.status_code == 200:
        response_200 = MergeQueuePurgeResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: PurgeMergeEntriesRequest,
) -> MergeQueuePurgeResult:
    """Batch purge merge queue entries

     Permanently deletes multiple terminal merge queue entries from the database by ID (at most 1000 ids;
    more is a 400 CollectionLimitExceeded). Returns a summary of purged and skipped entries. This cannot
    be undone.

    Args:
        body (PurgeMergeEntriesRequest):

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
    body: PurgeMergeEntriesRequest,
) -> MergeQueuePurgeResult:
    """Batch purge merge queue entries

     Permanently deletes multiple terminal merge queue entries from the database by ID (at most 1000 ids;
    more is a 400 CollectionLimitExceeded). Returns a summary of purged and skipped entries. This cannot
    be undone.

    Args:
        body (PurgeMergeEntriesRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
