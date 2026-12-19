from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.voyage import Voyage
from ...models.voyage_request import VoyageRequest
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: VoyageRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/voyages",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | Voyage:
    if response.status_code == 201:
        response_201 = Voyage.from_dict(response.json())

        return response_201

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: VoyageRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | Voyage:
    """Create a voyage

     Creates a voyage and dispatches its missions to the target vessel. It needs VesselId and at least
    one mission; with Draft true it is created empty, and its missions are added later with POST
    /api/v1/missions and VoyageId. A mission can name a Key, and a later mission can name it as
    ParentKey to become its child (it starts once the parent's last stage finishes; BranchStrategy sets
    whether it continues or forks the parent's branch). An unknown or later ParentKey returns 400 and
    creates nothing. Each mission may carry a CaptainTarget (Captain, Login or Runtime with optional
    Model, Strategy and Strict); a voyage-level CaptainTarget applies to every mission that names
    neither a target nor RequestedCaptainId; CaptainAssignments rows may name CaptainId, LoginId or
    Runtime (with Model and Strategy) and StrictCaptain. An invalid target is 400.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (VoyageRequest):

    """

    return client.call(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: VoyageRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | Voyage:
    """Create a voyage

     Creates a voyage and dispatches its missions to the target vessel. It needs VesselId and at least
    one mission; with Draft true it is created empty, and its missions are added later with POST
    /api/v1/missions and VoyageId. A mission can name a Key, and a later mission can name it as
    ParentKey to become its child (it starts once the parent's last stage finishes; BranchStrategy sets
    whether it continues or forks the parent's branch). An unknown or later ParentKey returns 400 and
    creates nothing. Each mission may carry a CaptainTarget (Captain, Login or Runtime with optional
    Model, Strategy and Strict); a voyage-level CaptainTarget applies to every mission that names
    neither a target nor RequestedCaptainId; CaptainAssignments rows may name CaptainId, LoginId or
    Runtime (with Model and Strategy) and StrictCaptain. An invalid target is 400.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (VoyageRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
