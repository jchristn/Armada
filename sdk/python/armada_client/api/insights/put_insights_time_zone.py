from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.insights_rollup_status import InsightsRollupStatus
from ...models.insights_time_zone_request import InsightsTimeZoneRequest


def _get_kwargs(
    *,
    body: InsightsTimeZoneRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/insights/time-zone",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> InsightsRollupStatus:
    if response.status_code == 200:
        response_200 = InsightsRollupStatus.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: InsightsTimeZoneRequest,
) -> InsightsRollupStatus:
    """Set the time zone of Insights

     Sets the time zone in which the days of the caller's tenant begin, as an IANA name. The next pass of
    the rollup counts every day whose rows are still there again; older days keep the time zone they
    were counted in. It takes a tenant administrator.

    Args:
        body (InsightsTimeZoneRequest):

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
    body: InsightsTimeZoneRequest,
) -> InsightsRollupStatus:
    """Set the time zone of Insights

     Sets the time zone in which the days of the caller's tenant begin, as an IANA name. The next pass of
    the rollup counts every day whose rows are still there again; older days keep the time zone they
    were counted in. It takes a tenant administrator.

    Args:
        body (InsightsTimeZoneRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
