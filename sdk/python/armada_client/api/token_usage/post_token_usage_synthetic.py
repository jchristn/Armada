from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.token_usage_synthetic_request import TokenUsageSyntheticRequest
from ...models.token_usage_synthetic_result import TokenUsageSyntheticResult


def _get_kwargs(
    *,
    body: TokenUsageSyntheticRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/token-usage/synthetic",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> TokenUsageSyntheticResult:
    if response.status_code == 200:
        response_200 = TokenUsageSyntheticResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: TokenUsageSyntheticRequest,
) -> TokenUsageSyntheticResult:
    """Import explicitly synthetic usage for screenshots

     Admin-only import of 1-500 historical simulated records. No inference calls or mission dispatch.
    Sources and ownership are assigned by the server; identical ordered batches are idempotent.

    Args:
        body (TokenUsageSyntheticRequest):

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
    body: TokenUsageSyntheticRequest,
) -> TokenUsageSyntheticResult:
    """Import explicitly synthetic usage for screenshots

     Admin-only import of 1-500 historical simulated records. No inference calls or mission dispatch.
    Sources and ownership are assigned by the server; identical ordered batches are idempotent.

    Args:
        body (TokenUsageSyntheticRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
