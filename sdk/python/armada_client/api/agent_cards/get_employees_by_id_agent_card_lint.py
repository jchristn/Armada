from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.agent_card_lint import AgentCardLint


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/employees/{id}/agent-card/lint".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> AgentCardLint:
    if response.status_code == 200:
        response_200 = AgentCardLint.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> AgentCardLint:
    """Lint an employee's Agent Card

     Checks the card: a missing description, a skill without an example, no skill, and a card over 32768
    bytes.

    Args:
        id (str): Employee ID (emp_ prefix) or handle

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
) -> AgentCardLint:
    """Lint an employee's Agent Card

     Checks the card: a missing description, a skill without an example, no skill, and a card over 32768
    bytes.

    Args:
        id (str): Employee ID (emp_ prefix) or handle

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
