from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.mission_assignment_explanation import MissionAssignmentExplanation


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/missions/{id}/assignment".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> MissionAssignmentExplanation:
    if response.status_code == 200:
        response_200 = MissionAssignmentExplanation.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> MissionAssignmentExplanation:
    """Explain a mission's assignment

     Why this employee runs the mission on this captain: the employee and how it was chosen, the captain,
    model, login and tier, who chose the captain (Person, Executive, Planner, Default or Ladder), the
    reason code, the slice's fit result and size band, how many times the ladder moved the work to a
    stronger captain, the captains passed over with their reasons (at most 25, from the latest selection
    decision), and the employee's first-pass rate on this captain over the last 90 days.

    Args:
        id (str): Mission ID (msn_ prefix)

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
) -> MissionAssignmentExplanation:
    """Explain a mission's assignment

     Why this employee runs the mission on this captain: the employee and how it was chosen, the captain,
    model, login and tier, who chose the captain (Person, Executive, Planner, Default or Ladder), the
    reason code, the slice's fit result and size band, how many times the ladder moved the work to a
    stronger captain, the captains passed over with their reasons (at most 25, from the latest selection
    decision), and the employee's first-pass rate on this captain over the last 90 days.

    Args:
        id (str): Mission ID (msn_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
