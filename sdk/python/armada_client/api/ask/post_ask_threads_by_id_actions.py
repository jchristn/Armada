from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.ask_action_proposal import AskActionProposal
from ...models.ask_action_request import AskActionRequest


def _get_kwargs(
    id: str,
    *,
    body: AskActionRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/ask/threads/{id}/actions".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> AskActionProposal:
    if response.status_code == 200:
        response_200 = AskActionProposal.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: AskActionRequest,
) -> AskActionProposal:
    """Run a quick action

     Runs an MCP tool (same names and argument shapes as MCP) as an already-approved QuickAction proposal
    and returns the executed proposal.

    Args:
        id (str): Thread ID (ath_ prefix)
        body (AskActionRequest):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: AskActionRequest,
) -> AskActionProposal:
    """Run a quick action

     Runs an MCP tool (same names and argument shapes as MCP) as an already-approved QuickAction proposal
    and returns the executed proposal.

    Args:
        id (str): Thread ID (ath_ prefix)
        body (AskActionRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
