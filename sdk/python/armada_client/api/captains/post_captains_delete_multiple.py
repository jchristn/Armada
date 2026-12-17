from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.delete_multiple_request import DeleteMultipleRequest
from ...models.delete_multiple_result import DeleteMultipleResult


def _get_kwargs(
    *,
    body: DeleteMultipleRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/captains/delete/multiple",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> DeleteMultipleResult:
    if response.status_code == 200:
        response_200 = DeleteMultipleResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: DeleteMultipleRequest,
) -> DeleteMultipleResult:
    """Batch delete multiple captains

     Permanently deletes multiple captains from the database by ID. Captains that are Working or have
    active missions are skipped. Ids may hold at most 1000 entries (400 with Data.Code
    CollectionLimitExceeded otherwise), which also bounds Skipped. Returns a summary of deleted and
    skipped entries. This cannot be undone.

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
) -> DeleteMultipleResult:
    """Batch delete multiple captains

     Permanently deletes multiple captains from the database by ID. Captains that are Working or have
    active missions are skipped. Ids may hold at most 1000 entries (400 with Data.Code
    CollectionLimitExceeded otherwise), which also bounds Skipped. Returns a summary of deleted and
    skipped entries. This cannot be undone.

    Args:
        body (DeleteMultipleRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
