from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.doctor_check_result import DoctorCheckResult


def _get_kwargs() -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/doctor",
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> list[DoctorCheckResult]:
    if response.status_code == 200:
        response_200 = []
        _response_200 = response.json()
        for response_200_item_data in _response_200:
            response_200_item = DoctorCheckResult.from_dict(response_200_item_data)

            response_200.append(response_200_item)

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
) -> list[DoctorCheckResult]:
    """Run system health diagnostics

     Runs 16 system health checks (settings, git, database, server, stalled captains, failed missions,
    the eight agent runtimes Claude Code, Codex, Gemini CLI, Cursor, Mux, OpenCode, Pi and Antigravity,
    black box storage and the migration ledger) and returns results as a JSON array.

    """

    return client.call(_get_kwargs(), _parse_response)


async def asyncio(
    *,
    client: ArmadaClient,
) -> list[DoctorCheckResult]:
    """Run system health diagnostics

     Runs 16 system health checks (settings, git, database, server, stalled captains, failed missions,
    the eight agent runtimes Claude Code, Codex, Gemini CLI, Cursor, Mux, OpenCode, Pi and Antigravity,
    black box storage and the migration ledger) and returns results as a JSON array.

    """

    return await client.call_async(_get_kwargs(), _parse_response)
