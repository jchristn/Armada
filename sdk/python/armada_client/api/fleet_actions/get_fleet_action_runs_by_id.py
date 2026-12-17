from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.fleet_action_run_detail import FleetActionRunDetail


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/fleet-action-runs/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> FleetActionRunDetail:
    if response.status_code == 200:
        response_200 = FleetActionRunDetail.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> FleetActionRunDetail:
    """Get a fleet action run

     Returns the run with its target counts. Targets are not embedded: page them with POST /api/v1/fleet-
    action-runs/{id}/targets/enumerate, and read one target's output with the target endpoint.

    Args:
        id (str): Run ID (far_ prefix)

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
) -> FleetActionRunDetail:
    """Get a fleet action run

     Returns the run with its target counts. Targets are not embedded: page them with POST /api/v1/fleet-
    action-runs/{id}/targets/enumerate, and read one target's output with the target endpoint.

    Args:
        id (str): Run ID (far_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
