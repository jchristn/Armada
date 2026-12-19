from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.chat_channel_check import ChatChannelCheck
from ...models.chat_channel_check_request import ChatChannelCheckRequest


def _get_kwargs(
    id: str,
    *,
    body: ChatChannelCheckRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/chat/connections/{id}/check-channel".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> ChatChannelCheck:
    if response.status_code == 200:
        response_200 = ChatChannelCheck.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: ChatChannelCheckRequest,
) -> ChatChannelCheck:
    """Check a channel before it is linked

     Asks the service whether the channel exists and the app is in it, and for its name. Takes the
    channel's id, the link to it, or the #name of a Slack channel (looked up in the workspace), and
    answers the id. Stores nothing. Ready says whether it can be linked now, Code and Message what is in
    the way. Teams tells a bot no name. Tenant admins.

    Args:
        id (str): Connection ID (chc_ prefix) or name
        body (ChatChannelCheckRequest):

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
    body: ChatChannelCheckRequest,
) -> ChatChannelCheck:
    """Check a channel before it is linked

     Asks the service whether the channel exists and the app is in it, and for its name. Takes the
    channel's id, the link to it, or the #name of a Slack channel (looked up in the workspace), and
    answers the id. Stores nothing. Ready says whether it can be linked now, Code and Message what is in
    the way. Teams tells a bot no name. Tenant admins.

    Args:
        id (str): Connection ID (chc_ prefix) or name
        body (ChatChannelCheckRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
