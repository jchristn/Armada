from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.harbor_metrics import HarborMetrics
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    range_: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["range"] = range_

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/harbors/{id}/metrics".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> HarborMetrics:
    if response.status_code == 200:
        response_200 = HarborMetrics.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    range_: str | Unset = UNSET,
) -> HarborMetrics:
    """[Experimental] Get a Harbor's metrics

     Returns charts for one Harbor over a window: jobs finished and failed per bucket (missions and other
    launches apart), slot usage (peak and average concurrent jobs against its capacity), launch speed
    per runtime (median and p95 time to first output and total runtime), link health (connected,
    reconnecting, and down stretches, and heartbeat round-trip times), token usage by runtime and model,
    and slots, tokens and launch speed by employee (the employees the caller may see by name; the rest
    as Others). range is 1h (1-minute buckets), 24h (30-minute buckets, the default), or 7d (3-hour
    buckets).

    Args:
        id (str): Harbor ID (hbr_ prefix)
        range_ (str | Unset): Window: 1h, 24h (default), or 7d

    """

    return client.call(
        _get_kwargs(
            id=id,
            range_=range_,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    range_: str | Unset = UNSET,
) -> HarborMetrics:
    """[Experimental] Get a Harbor's metrics

     Returns charts for one Harbor over a window: jobs finished and failed per bucket (missions and other
    launches apart), slot usage (peak and average concurrent jobs against its capacity), launch speed
    per runtime (median and p95 time to first output and total runtime), link health (connected,
    reconnecting, and down stretches, and heartbeat round-trip times), token usage by runtime and model,
    and slots, tokens and launch speed by employee (the employees the caller may see by name; the rest
    as Others). range is 1h (1-minute buckets), 24h (30-minute buckets, the default), or 7d (3-hour
    buckets).

    Args:
        id (str): Harbor ID (hbr_ prefix)
        range_ (str | Unset): Window: 1h, 24h (default), or 7d

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            range_=range_,
        ),
        _parse_response,
    )
