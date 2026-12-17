from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.battery_run import BatteryRun


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/battery/runs/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> BatteryRun:
    if response.status_code == 200:
        response_200 = BatteryRun.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> BatteryRun:
    """Get a battery run

     The run with its provenance (seed, sampling settings, battery version, configuration revision) and
    outcome counts. The per-task results are not embedded: page them with GET
    /api/v1/battery/runs/{id}/results or POST /api/v1/battery/runs/{id}/results/enumerate. 404 when the
    run does not exist or belongs to another tenant.

    Args:
        id (str): Run ID (bat_ prefix)

    """

    return client.call(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
) -> BatteryRun:
    """Get a battery run

     The run with its provenance (seed, sampling settings, battery version, configuration revision) and
    outcome counts. The per-task results are not embedded: page them with GET
    /api/v1/battery/runs/{id}/results or POST /api/v1/battery/runs/{id}/results/enumerate. 404 when the
    run does not exist or belongs to another tenant.

    Args:
        id (str): Run ID (bat_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
