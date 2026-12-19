from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.insights_rollup_request import InsightsRollupRequest
from ...models.insights_rollup_result import InsightsRollupResult


def _get_kwargs(
    *,
    body: InsightsRollupRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/insights/rollup",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> InsightsRollupResult:
    if response.status_code == 200:
        response_200 = InsightsRollupResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: InsightsRollupRequest,
) -> InsightsRollupResult:
    """Roll up days again

     Counts a range of days of the caller's tenant again. A day is replaced whole and keeps the chain of
    managers it was first counted with, so the same range can be rolled up any number of times. A day
    whose rows were already deleted by retention is refused. It takes a tenant administrator.

    Args:
        body (InsightsRollupRequest):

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
    body: InsightsRollupRequest,
) -> InsightsRollupResult:
    """Roll up days again

     Counts a range of days of the caller's tenant again. A day is replaced whole and keeps the chain of
    managers it was first counted with, so the same range can be rolled up any number of times. A day
    whose rows were already deleted by retention is refused. It takes a tenant administrator.

    Args:
        body (InsightsRollupRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
