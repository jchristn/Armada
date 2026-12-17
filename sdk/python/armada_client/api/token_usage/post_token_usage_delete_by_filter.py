from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.delete_multiple_result import DeleteMultipleResult
from ...models.token_usage_query import TokenUsageQuery
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: TokenUsageQuery | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/token-usage/delete/by-filter",
    }

    if not isinstance(body, Unset):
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
    body: TokenUsageQuery | Unset = UNSET,
) -> DeleteMultipleResult:
    """Delete filtered token-usage records

     Deletes all token-usage records matching the supplied filters within the caller's scope.

    Args:
        body (TokenUsageQuery | Unset):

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
    body: TokenUsageQuery | Unset = UNSET,
) -> DeleteMultipleResult:
    """Delete filtered token-usage records

     Deletes all token-usage records matching the supplied filters within the caller's scope.

    Args:
        body (TokenUsageQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
