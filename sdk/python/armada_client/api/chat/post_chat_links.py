from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.chat_link import ChatLink
from ...models.chat_link_request import ChatLinkRequest


def _get_kwargs(
    *,
    body: ChatLinkRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/chat/links",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> ChatLink:
    if response.status_code == 201:
        response_201 = ChatLink.from_dict(response.json())

        return response_201

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: ChatLinkRequest,
) -> ChatLink:
    """Link a chat channel

     A tenant admin's act from a signed-in session. ChannelId is the provider's id, the link that the
    service copies for the channel, the #name of a Slack channel, or direct for direct messages to the
    app; the link stores the id. Kind is Office (what people write is said to Employee, an executive),
    TeamFeed (the team below Employee), Lineage (LineageId) or NeedsYou. Posters is LinkedPeople, or
    NamedPeople with UserIds. Listen is Mentions or Everything: with Mentions only what mentions the app
    counts; with Everything an Office also hears the other messages, which wait and wake Employee once
    per channel after 10 seconds of quiet or 60 seconds at most, while only a mention or a reply in its
    own thread is said to it. Show is Summaries or Full. OutsidersMayWake, for an Office, lets people
    who have not linked an account wake Employee; it reads what they write as information, never as an
    order. HasOutsidePeople warns that people from outside read the channel; it is set by itself when
    the provider says so. AnswerKinds, for NeedsYou, names the inbox kinds that linked people may answer
    with a button: review, landing_failed, deployment_approval, proposal, cli_permission,
    wake_attention, failed. None at first.

    Args:
        body (ChatLinkRequest):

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
    body: ChatLinkRequest,
) -> ChatLink:
    """Link a chat channel

     A tenant admin's act from a signed-in session. ChannelId is the provider's id, the link that the
    service copies for the channel, the #name of a Slack channel, or direct for direct messages to the
    app; the link stores the id. Kind is Office (what people write is said to Employee, an executive),
    TeamFeed (the team below Employee), Lineage (LineageId) or NeedsYou. Posters is LinkedPeople, or
    NamedPeople with UserIds. Listen is Mentions or Everything: with Mentions only what mentions the app
    counts; with Everything an Office also hears the other messages, which wait and wake Employee once
    per channel after 10 seconds of quiet or 60 seconds at most, while only a mention or a reply in its
    own thread is said to it. Show is Summaries or Full. OutsidersMayWake, for an Office, lets people
    who have not linked an account wake Employee; it reads what they write as information, never as an
    order. HasOutsidePeople warns that people from outside read the channel; it is set by itself when
    the provider says so. AnswerKinds, for NeedsYou, names the inbox kinds that linked people may answer
    with a button: review, landing_failed, deployment_approval, proposal, cli_permission,
    wake_attention, failed. None at first.

    Args:
        body (ChatLinkRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
