from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.fleet_action_run_target import FleetActionRunTarget


def _get_kwargs(
    id: str,
    target_id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/fleet-action-runs/{id}/targets/{target_id}".format(
            id=quote(str(id), safe=""),
            target_id=quote(str(target_id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> FleetActionRunTarget:
    if response.status_code == 200:
        response_200 = FleetActionRunTarget.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    target_id: str,
    *,
    client: ArmadaClient,
) -> FleetActionRunTarget:
    """Get a fleet action run target

     Returns one target including RenderedText, OutputText and ErrorText.

    Args:
        id (str): Run ID (far_ prefix)
        target_id (str): Target ID (fat_ prefix)

    """

    return client.call(
        _get_kwargs(
            id=id,
            target_id=target_id,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    target_id: str,
    *,
    client: ArmadaClient,
) -> FleetActionRunTarget:
    """Get a fleet action run target

     Returns one target including RenderedText, OutputText and ErrorText.

    Args:
        id (str): Run ID (far_ prefix)
        target_id (str): Target ID (fat_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            target_id=target_id,
        ),
        _parse_response,
    )
