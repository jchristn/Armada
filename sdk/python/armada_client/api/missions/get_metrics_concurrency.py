from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.concurrency_metrics import ConcurrencyMetrics
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    from_: str | Unset = UNSET,
    to: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["from"] = from_

    params["to"] = to

    params["vesselId"] = vessel_id

    params["captainId"] = captain_id

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/metrics/concurrency",
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> ConcurrencyMetrics:
    if response.status_code == 200:
        response_200 = ConcurrencyMetrics.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    from_: str | Unset = UNSET,
    to: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
) -> ConcurrencyMetrics:
    """Get concurrency wait aggregates

     Aggregates recorded mission waits over a window for charts: slot wait p50/p95/max per mission, wait
    seconds by gate, and about 48 time buckets (5 minutes to 1 day wide) with missions waiting and wait
    seconds by gate. The window defaults to the last 24 hours and can be at most 31 days. Truncated is
    true when more than 50000 intervals matched. captainId narrows to waits attributed to a captain: the
    waits of missions it went on to run (stamped when it takes the mission) and the open waits of
    missions pinned to it with RequestedCaptainId. Unpinned missions that are still waiting belong to no
    captain yet.

    Args:
        from_ (str | Unset): Window start (ISO 8601; default 24 hours before to)
        to (str | Unset): Window end (ISO 8601; default now)
        vessel_id (str | Unset): Only waits on this vessel (vsl_ prefix)
        captain_id (str | Unset): Only waits attributed to this captain (cpt_ prefix)

    """

    return client.call(
        _get_kwargs(
            from_=from_,
            to=to,
            vessel_id=vessel_id,
            captain_id=captain_id,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    from_: str | Unset = UNSET,
    to: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
) -> ConcurrencyMetrics:
    """Get concurrency wait aggregates

     Aggregates recorded mission waits over a window for charts: slot wait p50/p95/max per mission, wait
    seconds by gate, and about 48 time buckets (5 minutes to 1 day wide) with missions waiting and wait
    seconds by gate. The window defaults to the last 24 hours and can be at most 31 days. Truncated is
    true when more than 50000 intervals matched. captainId narrows to waits attributed to a captain: the
    waits of missions it went on to run (stamped when it takes the mission) and the open waits of
    missions pinned to it with RequestedCaptainId. Unpinned missions that are still waiting belong to no
    captain yet.

    Args:
        from_ (str | Unset): Window start (ISO 8601; default 24 hours before to)
        to (str | Unset): Window end (ISO 8601; default now)
        vessel_id (str | Unset): Only waits on this vessel (vsl_ prefix)
        captain_id (str | Unset): Only waits attributed to this captain (cpt_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            from_=from_,
            to=to,
            vessel_id=vessel_id,
            captain_id=captain_id,
        ),
        _parse_response,
    )
