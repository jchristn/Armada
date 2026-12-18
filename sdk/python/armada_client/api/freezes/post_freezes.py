from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.freeze_detail import FreezeDetail
from ...models.freeze_request import FreezeRequest
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: FreezeRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/freezes",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> FreezeDetail | IdempotentReplayNotice:
    if response.status_code == 201:
        response_201 = FreezeDetail.from_dict(response.json())

        return response_201

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: FreezeRequest,
    idempotency_key: str | Unset = UNSET,
) -> FreezeDetail | IdempotentReplayNotice:
    """Place a freeze

     Holds an employee, a subtree, a lineage, the caller's tenant or the server until the freeze is
    released: queued missions wait with the blocker Frozen, and check, fleet action and battery runs are
    refused with the code Frozen. A running mission finishes its run, and its landing waits. With Cancel
    the running work stops too: a stopped mission is Cancelled, as when its captain is stopped, and what
    it did stays on its branch. Failures names work that did not confirm its stop; Armada tries it
    again. Placing the same freeze twice returns the one that is there. A person who belongs to the
    office of an executive (its owner or a member) may freeze it and any employee, subtree or lineage
    under it; a person may freeze the lineage of their own direct dispatch; a tenant admin the tenant
    and a global admin the server; an employee only below itself.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (FreezeRequest):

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
    body: FreezeRequest,
    idempotency_key: str | Unset = UNSET,
) -> FreezeDetail | IdempotentReplayNotice:
    """Place a freeze

     Holds an employee, a subtree, a lineage, the caller's tenant or the server until the freeze is
    released: queued missions wait with the blocker Frozen, and check, fleet action and battery runs are
    refused with the code Frozen. A running mission finishes its run, and its landing waits. With Cancel
    the running work stops too: a stopped mission is Cancelled, as when its captain is stopped, and what
    it did stays on its branch. Failures names work that did not confirm its stop; Armada tries it
    again. Placing the same freeze twice returns the one that is there. A person who belongs to the
    office of an executive (its owner or a member) may freeze it and any employee, subtree or lineage
    under it; a person may freeze the lineage of their own direct dispatch; a tenant admin the tenant
    and a global admin the server; an employee only below itself.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (FreezeRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
