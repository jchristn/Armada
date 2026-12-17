from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.voyage import Voyage
from ...models.voyage_request import VoyageRequest


def _get_kwargs(
    *,
    body: VoyageRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/voyages",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Voyage:
    if response.status_code == 201:
        response_201 = Voyage.from_dict(response.json())

        return response_201

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: VoyageRequest,
) -> Voyage:
    """Create a voyage

     Creates a new voyage with optional missions. Missions are automatically dispatched to the target
    vessel. A mission can name a Key, and a later mission can name it as ParentKey to become its child
    (it starts once the parent's last stage finishes; BranchStrategy sets whether it continues or forks
    the parent's branch). An unknown or later ParentKey returns 400 and creates nothing. Each mission
    may carry a CaptainTarget (Captain, Login or Runtime with optional Model, Strategy and Strict); a
    voyage-level CaptainTarget applies to every mission that names neither a target nor
    RequestedCaptainId; CaptainAssignments rows may name CaptainId, LoginId or Runtime (with Model and
    Strategy) and StrictCaptain. An invalid target is 400.

    Args:
        body (VoyageRequest):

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
    body: VoyageRequest,
) -> Voyage:
    """Create a voyage

     Creates a new voyage with optional missions. Missions are automatically dispatched to the target
    vessel. A mission can name a Key, and a later mission can name it as ParentKey to become its child
    (it starts once the parent's last stage finishes; BranchStrategy sets whether it continues or forks
    the parent's branch). An unknown or later ParentKey returns 400 and creates nothing. Each mission
    may carry a CaptainTarget (Captain, Login or Runtime with optional Model, Strategy and Strict); a
    voyage-level CaptainTarget applies to every mission that names neither a target nor
    RequestedCaptainId; CaptainAssignments rows may name CaptainId, LoginId or Runtime (with Model and
    Strategy) and StrictCaptain. An invalid target is 400.

    Args:
        body (VoyageRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
