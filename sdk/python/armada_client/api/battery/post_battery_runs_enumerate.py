from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.battery_run_query import BatteryRunQuery
from ...models.enumeration_result_of_battery_run import EnumerationResultOfBatteryRun
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: BatteryRunQuery | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/battery/runs/enumerate",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfBatteryRun:
    if response.status_code == 200:
        response_200 = EnumerationResultOfBatteryRun.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: BatteryRunQuery | Unset = UNSET,
) -> EnumerationResultOfBatteryRun:
    """Enumerate battery runs

     The POST form of GET /api/v1/battery/runs: one page of battery runs, newest first, without their
    per-task results. The JSON body (BatteryRunQuery) carries TenantId (global admins only), CaptainId,
    Status, MaxResults (1-1000, default 25), Skip and ContinuationToken; an empty body returns the first
    page. Captain sessions are refused.

    Args:
        body (BatteryRunQuery | Unset):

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
    body: BatteryRunQuery | Unset = UNSET,
) -> EnumerationResultOfBatteryRun:
    """Enumerate battery runs

     The POST form of GET /api/v1/battery/runs: one page of battery runs, newest first, without their
    per-task results. The JSON body (BatteryRunQuery) carries TenantId (global admins only), CaptainId,
    Status, MaxResults (1-1000, default 25), Skip and ContinuationToken; an empty body returns the first
    page. Captain sessions are refused.

    Args:
        body (BatteryRunQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
