from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.ask_action_proposal import AskActionProposal


def _get_kwargs(
    id: str,
    pid: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/ask/threads/{id}/proposals/{pid}/approve".format(
            id=quote(str(id), safe=""),
            pid=quote(str(pid), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> AskActionProposal:
    if response.status_code == 200:
        response_200 = AskActionProposal.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    pid: str,
    *,
    client: ArmadaClient,
) -> AskActionProposal:
    """Approve a proposal

     Executes the proposed tool in-process through the same MCP tool handler and returns the proposal
    (Executed or Failed). 409 when it is no longer pending.

    Args:
        id (str): Thread ID (ath_ prefix)
        pid (str): Proposal ID (aap_ prefix)

    """

    return client.call(
        _get_kwargs(
            id=id,
            pid=pid,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    pid: str,
    *,
    client: ArmadaClient,
) -> AskActionProposal:
    """Approve a proposal

     Executes the proposed tool in-process through the same MCP tool handler and returns the proposal
    (Executed or Failed). 409 when it is no longer pending.

    Args:
        id (str): Thread ID (ath_ prefix)
        pid (str): Proposal ID (aap_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            pid=pid,
        ),
        _parse_response,
    )
