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
        "url": "/api/v1/workflow-profiles/delete/multiple",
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
    """Batch delete multiple workflow profiles

     Permanently deletes multiple workflow profiles by ID (at most 1000 ids; more is 400
    CollectionLimitExceeded). Ids that are missing, outside the caller's scope, or not editable by the
    caller are skipped with a reason. This cannot be undone.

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
    """Batch delete multiple workflow profiles

     Permanently deletes multiple workflow profiles by ID (at most 1000 ids; more is 400
    CollectionLimitExceeded). Ids that are missing, outside the caller's scope, or not editable by the
    caller are skipped with a reason. This cannot be undone.

    Args:
        body (DeleteMultipleRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
