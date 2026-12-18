from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.conversation_action import ConversationAction


def _get_kwargs() -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/conversations/actions",
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> list[ConversationAction]:
    if response.status_code == 200:
        response_200 = []
        _response_200 = response.json()
        for response_200_item_data in _response_200:
            response_200_item = ConversationAction.from_dict(response_200_item_data)

            response_200.append(response_200_item)

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
) -> list[ConversationAction]:
    """List actions

    Returns the actions a conversation offers, each with its MCP tool and argument schema.

    """

    return client.call(_get_kwargs(), _parse_response)


async def asyncio(
    *,
    client: ArmadaClient,
) -> list[ConversationAction]:
    """List actions

    Returns the actions a conversation offers, each with its MCP tool and argument schema.

    """

    return await client.call_async(_get_kwargs(), _parse_response)
