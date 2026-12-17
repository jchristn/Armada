from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_token_usage_record import EnumerationResultOfTokenUsageRecord
from ...models.token_usage_query import TokenUsageQuery
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: TokenUsageQuery | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/token-usage/enumerate",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfTokenUsageRecord:
    if response.status_code == 200:
        response_200 = EnumerationResultOfTokenUsageRecord.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: TokenUsageQuery | Unset = UNSET,
) -> EnumerationResultOfTokenUsageRecord:
    """Enumerate token-usage records

     One page of token-usage records scoped to the authenticated caller. The JSON body (TokenUsageQuery)
    carries the filters, MaxResults (1 to 1000, default 25), Skip and ContinuationToken; querystring
    values override it.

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
) -> EnumerationResultOfTokenUsageRecord:
    """Enumerate token-usage records

     One page of token-usage records scoped to the authenticated caller. The JSON body (TokenUsageQuery)
    carries the filters, MaxResults (1 to 1000, default 25), Skip and ContinuationToken; querystring
    values override it.

    Args:
        body (TokenUsageQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
