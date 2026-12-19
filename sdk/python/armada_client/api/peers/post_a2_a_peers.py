from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.a2a_peer_registration import A2APeerRegistration
from ...models.a2a_peer_request import A2APeerRequest
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: A2APeerRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/a2a/peers",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> A2APeerRegistration | IdempotentReplayNotice:
    if response.status_code == 201:
        response_201 = A2APeerRegistration.from_dict(response.json())

        return response_201

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: A2APeerRequest,
    idempotency_key: str | Unset = UNSET,
) -> A2APeerRegistration | IdempotentReplayNotice:
    """Register a peer

     Registers another agent system (a peer) that may send tasks to this Admiral's exposed employees over
    A2A. Its scope is a list of employees (IDs or names) and duties; its rates default to 60 tasks an
    hour, 5 at once and 500 a day. The answer carries its credential (armada_peer_ prefix) once; Armada
    keeps only its hash. A person's act: a run or an employee's credential is refused.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (A2APeerRequest):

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
    body: A2APeerRequest,
    idempotency_key: str | Unset = UNSET,
) -> A2APeerRegistration | IdempotentReplayNotice:
    """Register a peer

     Registers another agent system (a peer) that may send tasks to this Admiral's exposed employees over
    A2A. Its scope is a list of employees (IDs or names) and duties; its rates default to 60 tasks an
    hour, 5 at once and 500 a day. The answer carries its credential (armada_peer_ prefix) once; Armada
    keeps only its hash. A person's act: a run or an employee's credential is refused.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (A2APeerRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
