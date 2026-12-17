from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.workspace_open_terminal_result import WorkspaceOpenTerminalResult


def _get_kwargs(
    vessel_id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/workspace/vessels/{vessel_id}/open-terminal".format(
            vessel_id=quote(str(vessel_id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> WorkspaceOpenTerminalResult:
    if response.status_code == 200:
        response_200 = WorkspaceOpenTerminalResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    vessel_id: str,
    *,
    client: ArmadaClient,
) -> WorkspaceOpenTerminalResult:
    """Open a terminal at the vessel checkout

     Opens a terminal window at the vessel's checkout on the computer that holds it: the Harbor's desktop
    (its owner or an admin of its tenant; the Harbor must advertise open-terminal), or the Admiral's
    desktop when the request comes from the Admiral's own computer (admins). Returns opened=false with
    the path and a message when it cannot, for example when the Harbor is offline or older, or the
    Admiral runs in a container.

    Args:
        vessel_id (str): Vessel ID (vsl_ prefix)

    """

    return client.call(
        _get_kwargs(
            vessel_id=vessel_id,
        ),
        _parse_response,
    )


async def asyncio(
    vessel_id: str,
    *,
    client: ArmadaClient,
) -> WorkspaceOpenTerminalResult:
    """Open a terminal at the vessel checkout

     Opens a terminal window at the vessel's checkout on the computer that holds it: the Harbor's desktop
    (its owner or an admin of its tenant; the Harbor must advertise open-terminal), or the Admiral's
    desktop when the request comes from the Admiral's own computer (admins). Returns opened=false with
    the path and a message when it cannot, for example when the Harbor is offline or older, or the
    Admiral runs in a container.

    Args:
        vessel_id (str): Vessel ID (vsl_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            vessel_id=vessel_id,
        ),
        _parse_response,
    )
