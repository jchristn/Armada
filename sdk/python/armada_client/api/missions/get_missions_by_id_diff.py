from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.mission_diff import MissionDiff


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/missions/{id}/diff".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> MissionDiff:
    if response.status_code == 200:
        response_200 = MissionDiff.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> MissionDiff:
    """Get diff for a mission

     Returns a saved diff or reads the mission worktree on its owning Admiral or Harbor host. An
    unavailable Harbor returns 503; a missing worktree without a saved diff returns 404.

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
) -> MissionDiff:
    """Get diff for a mission

     Returns a saved diff or reads the mission worktree on its owning Admiral or Harbor host. An
    unavailable Harbor returns 503; a missing worktree without a saved diff returns 404.

    Args:
        id (str): Mission ID (msn_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
