from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.workflow_profile import WorkflowProfile
from ...models.workflow_profile_input import WorkflowProfileInput
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: WorkflowProfileInput,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/workflow-profiles",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | WorkflowProfile:
    if response.status_code == 201:
        response_201 = WorkflowProfile.from_dict(response.json())

        return response_201

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: WorkflowProfileInput,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | WorkflowProfile:
    """Create a workflow profile

     Creates a tenant-scoped workflow profile used to run builds, tests, release helpers, and deploy
    checks. Naming a secret, or changing the address or a command of a record that has one, takes a
    signed-in person with an elevation: a token is refused (403 PersonOnly, ElevationRequired or
    AccountHeld). Creating or changing a stored command takes a signed-in person with an elevation, at
    the Admiral and not through the remote-access Proxy: a token is refused (403 PersonOnly,
    ElevationRequired or AccountHeld). Where the command can run on the Admiral's own host, while it
    holds more than one tenant, server admins only (403 AdmiralHostAdminOnly). A change that sets no new
    command, and running a stored command later, are not held.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (WorkflowProfileInput):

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
    body: WorkflowProfileInput,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | WorkflowProfile:
    """Create a workflow profile

     Creates a tenant-scoped workflow profile used to run builds, tests, release helpers, and deploy
    checks. Naming a secret, or changing the address or a command of a record that has one, takes a
    signed-in person with an elevation: a token is refused (403 PersonOnly, ElevationRequired or
    AccountHeld). Creating or changing a stored command takes a signed-in person with an elevation, at
    the Admiral and not through the remote-access Proxy: a token is refused (403 PersonOnly,
    ElevationRequired or AccountHeld). Where the command can run on the Admiral's own host, while it
    holds more than one tenant, server admins only (403 AdmiralHostAdminOnly). A change that sets no new
    command, and running a stored command later, are not held.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (WorkflowProfileInput):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
