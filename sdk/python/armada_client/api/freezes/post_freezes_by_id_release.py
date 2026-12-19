from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.freeze import Freeze
from ...models.freeze_release_request import FreezeReleaseRequest
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: FreezeReleaseRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/freezes/{id}/release".format(
            id=quote(str(id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Freeze | IdempotentReplayNotice:
    if response.status_code == 200:
        response_200 = Freeze.from_dict(response.json())

        return response_200

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: FreezeReleaseRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> Freeze | IdempotentReplayNotice:
    """Release a freeze

     Lets the held work go: queued missions start and held landings run. It takes the approver set of the
    frozen scope: the owner of its executive, the members of the office who may approve, and the tenant
    admins; for a lineage with no executive, the people it runs for. A tenant admin releases a freeze of
    the tenant, and a global admin one of the server. A run never releases one, and a freeze that a
    guard placed takes a signed-in person (PersonOnly). Releasing a released freeze changes nothing. A
    lineage that a guard froze takes two more answers: Limit gives this lineage alone a higher limit of
    that guard, at least what it has used and one more, and Action CloseLineage cancels its running and
    waiting work and closes it. Without either, a release allows the guard's limit once more.

    Args:
        id (str): Freeze ID (frz_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (FreezeReleaseRequest | Unset):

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
    body: FreezeReleaseRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> Freeze | IdempotentReplayNotice:
    """Release a freeze

     Lets the held work go: queued missions start and held landings run. It takes the approver set of the
    frozen scope: the owner of its executive, the members of the office who may approve, and the tenant
    admins; for a lineage with no executive, the people it runs for. A tenant admin releases a freeze of
    the tenant, and a global admin one of the server. A run never releases one, and a freeze that a
    guard placed takes a signed-in person (PersonOnly). Releasing a released freeze changes nothing. A
    lineage that a guard froze takes two more answers: Limit gives this lineage alone a higher limit of
    that guard, at least what it has used and one more, and Action CloseLineage cancels its running and
    waiting work and closes it. Without either, a release allows the guard's limit once more.

    Args:
        id (str): Freeze ID (frz_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (FreezeReleaseRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
