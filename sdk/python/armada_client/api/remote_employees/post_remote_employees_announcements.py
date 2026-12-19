from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.remote_announcement import RemoteAnnouncement
from ...models.remote_announcement_result import RemoteAnnouncementResult


def _get_kwargs(
    *,
    body: RemoteAnnouncement,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/remote-employees/announcements",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> RemoteAnnouncementResult:
    if response.status_code == 200:
        response_200 = RemoteAnnouncementResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: RemoteAnnouncement,
) -> RemoteAnnouncementResult:
    """Announce an agent

     Called by a peer, with its credential as the bearer token: announces the Agent Card URL of one of
    its agents and a lifetime in seconds (60 to 604800, default 3600). The first announcement makes a
    draft employee that a person, or an executive with Hire, accepts into a tree; announcing again
    renews it. An announcement that is not renewed expires, and the employee is then Unavailable.

    Args:
        body (RemoteAnnouncement):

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
    body: RemoteAnnouncement,
) -> RemoteAnnouncementResult:
    """Announce an agent

     Called by a peer, with its credential as the bearer token: announces the Agent Card URL of one of
    its agents and a lifetime in seconds (60 to 604800, default 3600). The first announcement makes a
    draft employee that a person, or an executive with Hire, accepts into a tree; announcing again
    renews it. An announcement that is not renewed expires, and the employee is then Unavailable.

    Args:
        body (RemoteAnnouncement):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
