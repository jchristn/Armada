from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.objective_reorder_request import ObjectiveReorderRequest
from ...models.objective_reorder_result import ObjectiveReorderResult
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: ObjectiveReorderRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/backlog/reorder",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | ObjectiveReorderResult:
    if response.status_code == 200:
        response_200 = ObjectiveReorderResult.from_dict(response.json())

        return response_200

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: ObjectiveReorderRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | ObjectiveReorderResult:
    """Reorder backlog items

     Applies 1 to 1000 explicit backlog rank updates using backlog terminology (more is 400
    CollectionLimitExceeded). Returns the number updated and each item id with its new rank, ordered by
    rank.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (ObjectiveReorderRequest):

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
    body: ObjectiveReorderRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | ObjectiveReorderResult:
    """Reorder backlog items

     Applies 1 to 1000 explicit backlog rank updates using backlog terminology (more is 400
    CollectionLimitExceeded). Returns the number updated and each item id with its new rank, ordered by
    rank.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (ObjectiveReorderRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
