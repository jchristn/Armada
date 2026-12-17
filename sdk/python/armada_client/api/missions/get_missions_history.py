from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.mission_history_summary_result import MissionHistorySummaryResult
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    from_utc: str | Unset = UNSET,
    to_utc: str | Unset = UNSET,
    bucket_minutes: str | Unset = UNSET,
    fleet_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["fromUtc"] = from_utc

    params["toUtc"] = to_utc

    params["bucketMinutes"] = bucket_minutes

    params["fleetId"] = fleet_id

    params["vesselId"] = vessel_id

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/missions/history",
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> MissionHistorySummaryResult:
    if response.status_code == 200:
        response_200 = MissionHistorySummaryResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    from_utc: str | Unset = UNSET,
    to_utc: str | Unset = UNSET,
    bucket_minutes: str | Unset = UNSET,
    fleet_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
) -> MissionHistorySummaryResult:
    """Get aggregated mission history

     Returns aggregated mission counts by time bucket for dashboard history charts. Counted in the
    database. The window (fromUtc to toUtc) divided by bucketMinutes may produce at most 1000 buckets; a
    request that would produce more is rejected with 400 and Data.Code CollectionLimitExceeded.

    Args:
        from_utc (str | Unset): Inclusive UTC start time
        to_utc (str | Unset): Exclusive UTC end time
        bucket_minutes (str | Unset): Bucket size in minutes
        fleet_id (str | Unset): Optional fleet filter
        vessel_id (str | Unset): Optional vessel filter

    """

    return client.call(
        _get_kwargs(
            from_utc=from_utc,
            to_utc=to_utc,
            bucket_minutes=bucket_minutes,
            fleet_id=fleet_id,
            vessel_id=vessel_id,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    from_utc: str | Unset = UNSET,
    to_utc: str | Unset = UNSET,
    bucket_minutes: str | Unset = UNSET,
    fleet_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
) -> MissionHistorySummaryResult:
    """Get aggregated mission history

     Returns aggregated mission counts by time bucket for dashboard history charts. Counted in the
    database. The window (fromUtc to toUtc) divided by bucketMinutes may produce at most 1000 buckets; a
    request that would produce more is rejected with 400 and Data.Code CollectionLimitExceeded.

    Args:
        from_utc (str | Unset): Inclusive UTC start time
        to_utc (str | Unset): Exclusive UTC end time
        bucket_minutes (str | Unset): Bucket size in minutes
        fleet_id (str | Unset): Optional fleet filter
        vessel_id (str | Unset): Optional vessel filter

    """

    return await client.call_async(
        _get_kwargs(
            from_utc=from_utc,
            to_utc=to_utc,
            bucket_minutes=bucket_minutes,
            fleet_id=fleet_id,
            vessel_id=vessel_id,
        ),
        _parse_response,
    )
