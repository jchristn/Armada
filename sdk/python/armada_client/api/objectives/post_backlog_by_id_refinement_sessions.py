from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.objective_refinement_session_create_request import ObjectiveRefinementSessionCreateRequest
from ...models.objective_refinement_session_detail import ObjectiveRefinementSessionDetail
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: ObjectiveRefinementSessionCreateRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/backlog/{id}/refinement-sessions".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | ObjectiveRefinementSessionDetail:
    if response.status_code == 201:
        response_201 = ObjectiveRefinementSessionDetail.from_dict(response.json())

        return response_201

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: ObjectiveRefinementSessionCreateRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | ObjectiveRefinementSessionDetail:
    """Create a backlog refinement session

     Creates a refinement session for a backlog item using an explicitly selected captain.

    Args:
        id (str): Backlog item ID (obj_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (ObjectiveRefinementSessionCreateRequest):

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
    body: ObjectiveRefinementSessionCreateRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | ObjectiveRefinementSessionDetail:
    """Create a backlog refinement session

     Creates a refinement session for a backlog item using an explicitly selected captain.

    Args:
        id (str): Backlog item ID (obj_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (ObjectiveRefinementSessionCreateRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
