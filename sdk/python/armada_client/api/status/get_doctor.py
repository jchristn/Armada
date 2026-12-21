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

     Runs up to 31 system health checks (settings, git, database, server, stalled captains, captains
    paused for a time, failed missions, for each of the eight agent CLIs (Claude Code, Codex, Gemini
    CLI, Cursor, Mux, OpenCode, Pi and Antigravity) the Harbors and the Admiral host that have it and
    whether the captains that need it can start, black box storage, the migration ledger, the
    containment level harness entries in the profile of a captain that cannot be kept away from them,
    the tokens that may approve for their owner, for admins the readers of the master key and the
    executives no captain can run, whether an Admiral holds the wake scheduler's lease, how late the
    oldest due wake is, scratch workspaces near their storage limits, the granted tool servers, triggers
    that need a person: no signing secret, or their last deliveries all refused or unable to start, and
    for admins the address Agent Cards name) and returns results as a JSON array. Budgets in force add a
    row that lists them, and chat connections a row that says whether they work, with more for a client
    secret that runs out and for a linked channel that is gone. Containment adds a line for authority
    that should wait for a separate account and one for wide authority on a shared Harbor, when it finds
    any.

    """

    return client.call(_get_kwargs(), _parse_response)


async def asyncio(
    *,
    client: ArmadaClient,
) -> list[DoctorCheckResult]:
    """Run system health diagnostics

     Runs up to 31 system health checks (settings, git, database, server, stalled captains, captains
    paused for a time, failed missions, for each of the eight agent CLIs (Claude Code, Codex, Gemini
    CLI, Cursor, Mux, OpenCode, Pi and Antigravity) the Harbors and the Admiral host that have it and
    whether the captains that need it can start, black box storage, the migration ledger, the
    containment level harness entries in the profile of a captain that cannot be kept away from them,
    the tokens that may approve for their owner, for admins the readers of the master key and the
    executives no captain can run, whether an Admiral holds the wake scheduler's lease, how late the
    oldest due wake is, scratch workspaces near their storage limits, the granted tool servers, triggers
    that need a person: no signing secret, or their last deliveries all refused or unable to start, and
    for admins the address Agent Cards name) and returns results as a JSON array. Budgets in force add a
    row that lists them, and chat connections a row that says whether they work, with more for a client
    secret that runs out and for a linked channel that is gone. Containment adds a line for authority
    that should wait for a separate account and one for wide authority on a shared Harbor, when it finds
    any.

    """

    return await client.call_async(_get_kwargs(), _parse_response)
