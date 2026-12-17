from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.captain_stop_result import CaptainStopResult


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/captains/{id}/stop".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> CaptainStopResult:
    if response.status_code == 200:
        response_200 = CaptainStopResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> CaptainStopResult:
    """Stop a captain

     Stops a running captain through its owning lifecycle and recalls it to idle only after confirmed
    exit. An unconfirmed stop returns Conflict and retains its assignment.

    Args:
        id (str): Captain ID (cpt_ prefix)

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
) -> CaptainStopResult:
    """Stop a captain

     Stops a running captain through its owning lifecycle and recalls it to idle only after confirmed
    exit. An unconfirmed stop returns Conflict and retains its assignment.

    Args:
        id (str): Captain ID (cpt_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
