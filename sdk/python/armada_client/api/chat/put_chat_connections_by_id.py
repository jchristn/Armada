from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.chat_connection import ChatConnection
from ...models.chat_connection_request import ChatConnectionRequest


def _get_kwargs(
    id: str,
    *,
    body: ChatConnectionRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/chat/connections/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> ChatConnection:
    if response.status_code == 200:
        response_200 = ChatConnection.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: ChatConnectionRequest,
) -> ChatConnection:
    """Change a chat connection

     A tenant admin's act from a signed-in session. A field left out is kept, the Provider does not
    change, and a credential given replaces the stored one. The connection is opened again.

    Args:
        id (str): Connection ID (chc_ prefix) or name
        body (ChatConnectionRequest):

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
    body: ChatConnectionRequest,
) -> ChatConnection:
    """Change a chat connection

     A tenant admin's act from a signed-in session. A field left out is kept, the Provider does not
    change, and a credential given replaces the stored one. The connection is opened again.

    Args:
        id (str): Connection ID (chc_ prefix) or name
        body (ChatConnectionRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
