from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.fleet_action_run import FleetActionRun


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/fleet-action-runs/{id}/cancel".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> FleetActionRun:
    if response.status_code == 200:
        response_200 = FleetActionRun.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> FleetActionRun:
    """Cancel a fleet action run

     Pending targets become Cancelled; running Command targets are killed; Mission targets have their
    unlanded voyages cancelled. Returns 409 when the run already finished.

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
) -> FleetActionRun:
    """Cancel a fleet action run

     Pending targets become Cancelled; running Command targets are killed; Mission targets have their
    unlanded voyages cancelled. Returns 409 when the run already finished.

    Args:
        id (str): Run ID (far_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
