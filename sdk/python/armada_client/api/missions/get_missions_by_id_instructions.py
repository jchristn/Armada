from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.mission_instructions import MissionInstructions


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/missions/{id}/instructions".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> MissionInstructions:
    if response.status_code == 200:
        response_200 = MissionInstructions.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> MissionInstructions:
    """Get mission instructions

     Returns the runtime-specific instruction file generated for a mission, such as CLAUDE.md,
    AGENTS.override.md, AGENTS.md, ARMADA.md, CURSOR.md, GEMINI.md, or MUX.md.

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
) -> MissionInstructions:
    """Get mission instructions

     Returns the runtime-specific instruction file generated for a mission, such as CLAUDE.md,
    AGENTS.override.md, AGENTS.md, ARMADA.md, CURSOR.md, GEMINI.md, or MUX.md.

    Args:
        id (str): Mission ID (msn_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
