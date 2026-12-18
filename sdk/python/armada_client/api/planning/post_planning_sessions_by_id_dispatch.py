from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.planning_session_dispatch_request import PlanningSessionDispatchRequest
from ...models.voyage import Voyage
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: PlanningSessionDispatchRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/planning-sessions/{id}/dispatch".format(
            id=quote(str(id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | Voyage:
    if response.status_code == 200:
        response_200 = Voyage.from_dict(response.json())

        return response_200

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: PlanningSessionDispatchRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | Voyage:
    """Dispatch from a planning session

     Creates a voyage from selected or inferred planning output and links it to every objective linked to
    the session. When linking would push an objective's id lists over MaxLinkedIds the call fails with
    400 CollectionLimitExceeded, naming the voyage that was dispatched.

    Args:
        id (str): Planning session ID (psn_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (PlanningSessionDispatchRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: PlanningSessionDispatchRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | Voyage:
    """Dispatch from a planning session

     Creates a voyage from selected or inferred planning output and links it to every objective linked to
    the session. When linking would push an objective's id lists over MaxLinkedIds the call fails with
    400 CollectionLimitExceeded, naming the voyage that was dispatched.

    Args:
        id (str): Planning session ID (psn_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (PlanningSessionDispatchRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
