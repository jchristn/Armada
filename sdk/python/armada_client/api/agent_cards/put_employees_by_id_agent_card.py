from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.agent_card_detail import AgentCardDetail
from ...models.agent_card_overrides_input import AgentCardOverridesInput


def _get_kwargs(
    id: str,
    *,
    body: AgentCardOverridesInput,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/employees/{id}/agent-card".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> AgentCardDetail:
    if response.status_code == 200:
        response_200 = AgentCardDetail.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: AgentCardOverridesInput,
) -> AgentCardDetail:
    """Override an employee's Agent Card

     Replaces what is written over the generated card: description, documentation and icon URLs,
    provider, input and output modes, and per skill (by its Id, such as duty-build or skill-skl_...) a
    name, description, tags, examples or Hidden. A skill Id the card does not generate adds a skill. An
    empty body restores the generated card. A person who may edit the employee writes it, and so does
    the run of an employee above it.

    Args:
        id (str): Employee ID (emp_ prefix) or handle
        body (AgentCardOverridesInput):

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
    body: AgentCardOverridesInput,
) -> AgentCardDetail:
    """Override an employee's Agent Card

     Replaces what is written over the generated card: description, documentation and icon URLs,
    provider, input and output modes, and per skill (by its Id, such as duty-build or skill-skl_...) a
    name, description, tags, examples or Hidden. A skill Id the card does not generate adds a skill. An
    empty body restores the generated card. A person who may edit the employee writes it, and so does
    the run of an employee above it.

    Args:
        id (str): Employee ID (emp_ prefix) or handle
        body (AgentCardOverridesInput):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
