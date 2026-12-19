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

     Runs up to 25 system health checks (settings, git, database, server, stalled captains, failed
    missions, the eight agent runtimes Claude Code, Codex, Gemini CLI, Cursor, Mux, OpenCode, Pi and
    Antigravity, black box storage, the migration ledger, the containment level harness entries in the
    profile of a captain that cannot be kept away from them, the tokens that may approve for their
    owner, and for admins the readers of the master key, the executives no captain can run, and the
    address Agent Cards name) and returns results as a JSON array. Budgets in force add a row that lists
    them. Containment adds a line for authority that should wait for a separate account and one for wide
    authority on a shared Harbor, when it finds any.

    """

    return client.call(_get_kwargs(), _parse_response)


async def asyncio(
    *,
    client: ArmadaClient,
) -> list[DoctorCheckResult]:
    """Run system health diagnostics

     Runs up to 25 system health checks (settings, git, database, server, stalled captains, failed
    missions, the eight agent runtimes Claude Code, Codex, Gemini CLI, Cursor, Mux, OpenCode, Pi and
    Antigravity, black box storage, the migration ledger, the containment level harness entries in the
    profile of a captain that cannot be kept away from them, the tokens that may approve for their
    owner, and for admins the readers of the master key, the executives no captain can run, and the
    address Agent Cards name) and returns results as a JSON array. Budgets in force add a row that lists
    them. Containment adds a line for authority that should wait for a separate account and one for wide
    authority on a shared Harbor, when it finds any.

    """

    return await client.call_async(_get_kwargs(), _parse_response)
