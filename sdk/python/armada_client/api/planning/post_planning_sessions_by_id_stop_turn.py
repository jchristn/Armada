from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.planning_session_detail import PlanningSessionDetail


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/planning-sessions/{id}/stop-turn".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> PlanningSessionDetail:
    if response.status_code == 200:
        response_200 = PlanningSessionDetail.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> PlanningSessionDetail:
    """Stop the current planning turn

     Aborts the in-flight planning turn (cancelling the captain runtime) while keeping the session active
    so the user can keep chatting.

    Args:
        id (str): Planning session ID (psn_ prefix)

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
) -> PlanningSessionDetail:
    """Stop the current planning turn

     Aborts the in-flight planning turn (cancelling the captain runtime) while keeping the session active
    so the user can keep chatting.

    Args:
        id (str): Planning session ID (psn_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
