from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.insights_rollup_status import InsightsRollupStatus


def _get_kwargs() -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/insights/status",
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> InsightsRollupStatus:
    if response.status_code == 200:
        response_200 = InsightsRollupStatus.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
) -> InsightsRollupStatus:
    """Get the state of the rollups

     How far the Insights tables of the caller's tenant are behind, and the time zone in which its days
    begin. Healthy is false when a table is more than an hour behind or was never written.

    """

    return client.call(_get_kwargs(), _parse_response)


async def asyncio(
    *,
    client: ArmadaClient,
) -> InsightsRollupStatus:
    """Get the state of the rollups

     How far the Insights tables of the caller's tenant are behind, and the time zone in which its days
    begin. Healthy is false when a table is more than an hour behind or was never written.

    """

    return await client.call_async(_get_kwargs(), _parse_response)
