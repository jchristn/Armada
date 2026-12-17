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
        "method": "get",
        "url": "/api/v1/planning-sessions/{id}".format(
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
    """Get a planning session

     Returns a planning session with its captain and vessel, the transcript's MessageCount, and
    LinkedObjectiveCount. The transcript itself is read with POST /api/v1/planning-
    sessions/{id}/messages/enumerate.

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
    """Get a planning session

     Returns a planning session with its captain and vessel, the transcript's MessageCount, and
    LinkedObjectiveCount. The transcript itself is read with POST /api/v1/planning-
    sessions/{id}/messages/enumerate.

    Args:
        id (str): Planning session ID (psn_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
