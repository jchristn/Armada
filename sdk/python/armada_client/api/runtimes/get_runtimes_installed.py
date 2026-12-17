from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.admiral_runtime_inventory import AdmiralRuntimeInventory


def _get_kwargs() -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/runtimes/installed",
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> AdmiralRuntimeInventory:
    if response.status_code == 200:
        response_200 = AdmiralRuntimeInventory.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
) -> AdmiralRuntimeInventory:
    """List the runtimes installed on the Admiral host

     Which runtimes the Admiral host can run, in the same shape a Harbor advertises them in
    Harbor.Capabilities: one entry per AgentRuntimeEnum name with Available and a Detail (the resolved
    CLI path, or why it is missing). Every CLI harness is checked with the Harbor's rules: Claude Code
    (claude), Codex (codex), Gemini (gemini), Cursor (cursor-agent), Mux (mux), OpenCode (opencode), Pi
    (pi, which must identify itself as pi) and Antigravity (agy). ApiEndpoint has no CLI and is always
    available. Read-only; any authenticated caller.

    """

    return client.call(_get_kwargs(), _parse_response)


async def asyncio(
    *,
    client: ArmadaClient,
) -> AdmiralRuntimeInventory:
    """List the runtimes installed on the Admiral host

     Which runtimes the Admiral host can run, in the same shape a Harbor advertises them in
    Harbor.Capabilities: one entry per AgentRuntimeEnum name with Available and a Detail (the resolved
    CLI path, or why it is missing). Every CLI harness is checked with the Harbor's rules: Claude Code
    (claude), Codex (codex), Gemini (gemini), Cursor (cursor-agent), Mux (mux), OpenCode (opencode), Pi
    (pi, which must identify itself as pi) and Antigravity (agy). ApiEndpoint has no CLI and is always
    available. Read-only; any authenticated caller.

    """

    return await client.call_async(_get_kwargs(), _parse_response)
