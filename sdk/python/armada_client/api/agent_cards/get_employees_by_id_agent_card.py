from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.agent_card_detail import AgentCardDetail


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/employees/{id}/agent-card".format(
            id=quote(str(id), safe=""),
        ),
    }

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
) -> AgentCardDetail:
    """Get an employee's Agent Card

     The A2A Agent Card generated from the employee as it is now (name, description, version = number of
    the active revision, a skill per duty and per skill it has), with the overrides written over it and
    the lint. Exposure says whether the card is published; it is None until a person raises it.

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
) -> AgentCardDetail:
    """Get an employee's Agent Card

     The A2A Agent Card generated from the employee as it is now (name, description, version = number of
    the active revision, a skill per duty and per skill it has), with the overrides written over it and
    the lint. Exposure says whether the card is published; it is None until a person raises it.

    Args:
        id (str): Employee ID (emp_ prefix) or handle

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
