from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.chat_connection import ChatConnection
from ...models.chat_connection_request import ChatConnectionRequest


def _get_kwargs(
    *,
    body: ChatConnectionRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/chat/connections",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> ChatConnection:
    if response.status_code == 201:
        response_201 = ChatConnection.from_dict(response.json())

        return response_201

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: ChatConnectionRequest,
) -> ChatConnection:
    """Connect Slack or Teams

     A tenant admin's act from a signed-in session. Slack takes BotToken (xoxb-) and AppToken (xapp-) and
    opens a socket. Teams takes WorkspaceId (the Microsoft tenant), AppId, ClientSecret and
    SecretExpiresUtc, the day the secret runs out, before which Armada warns; Delivery is Https
    (Microsoft calls InboundPath at the Admiral's public address) or Socket, a public preview of
    Microsoft for newly created bots only, which needs no public address. The credentials go into the
    vault and are never returned. State and LastError say whether it works. See docs/CHAT.md.

    Args:
        body (ChatConnectionRequest):

    """

    return client.call(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: ChatConnectionRequest,
) -> ChatConnection:
    """Connect Slack or Teams

     A tenant admin's act from a signed-in session. Slack takes BotToken (xoxb-) and AppToken (xapp-) and
    opens a socket. Teams takes WorkspaceId (the Microsoft tenant), AppId, ClientSecret and
    SecretExpiresUtc, the day the secret runs out, before which Armada warns; Delivery is Https
    (Microsoft calls InboundPath at the Admiral's public address) or Socket, a public preview of
    Microsoft for newly created bots only, which needs no public address. The credentials go into the
    vault and are never returned. State and LastError say whether it works. See docs/CHAT.md.

    Args:
        body (ChatConnectionRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
