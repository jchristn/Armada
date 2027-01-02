from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.mission import Mission


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/missions/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> Mission:
    if response.status_code == 200:
        response_200 = Mission.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> Mission:
    """Get a mission

     Returns a single mission by ID. A Pending mission carries AssignmentBlocker, the server's
    explanation of why no captain has taken it yet. An unfinished mission carries Standing: why it
    stands still, the next step and, where there is one the caller may run, the armada command. A
    mission whose captain is running carries Activity, the captain's latest tool call, text, or
    reasoning when its runtime streams structured output.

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
) -> Mission:
    """Get a mission

     Returns a single mission by ID. A Pending mission carries AssignmentBlocker, the server's
    explanation of why no captain has taken it yet. An unfinished mission carries Standing: why it
    stands still, the next step and, where there is one the caller may run, the armada command. A
    mission whose captain is running carries Activity, the captain's latest tool call, text, or
    reasoning when its runtime streams structured output.

    Args:
        id (str): Mission ID (msn_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
