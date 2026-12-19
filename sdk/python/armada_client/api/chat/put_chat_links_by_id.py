from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.chat_link import ChatLink
from ...models.chat_link_request import ChatLinkRequest


def _get_kwargs(
    id: str,
    *,
    body: ChatLinkRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/chat/links/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> ChatLink:
    if response.status_code == 200:
        response_200 = ChatLink.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: ChatLinkRequest,
) -> ChatLink:
    """Change a chat link

     A tenant admin's act from a signed-in session. A field left out is kept; the connection, the channel
    and the Kind do not change.

    Args:
        id (str): Link ID (chl_ prefix)
        body (ChatLinkRequest):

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
    body: ChatLinkRequest,
) -> ChatLink:
    """Change a chat link

     A tenant admin's act from a signed-in session. A field left out is kept; the connection, the channel
    and the Kind do not change.

    Args:
        id (str): Link ID (chl_ prefix)
        body (ChatLinkRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
