from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.black_box_note import BlackBoxNote
from ...models.black_box_note_add_request import BlackBoxNoteAddRequest
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: BlackBoxNoteAddRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/blackbox/{id}/notes".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> BlackBoxNote | IdempotentReplayNotice:
    if response.status_code == 200:
        response_200 = BlackBoxNote.from_dict(response.json())

        return response_200

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: BlackBoxNoteAddRequest,
    idempotency_key: str | Unset = UNSET,
) -> BlackBoxNote | IdempotentReplayNotice:
    """Add a note to a black box entry

     Adds a note (body 1 to 8000 characters; authorKind defaults to Operator). Briefs include the ten
    newest notes. 400 InvalidArgument for an empty or oversized body.

    Args:
        id (str): Black box entry ID (bbx_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (BlackBoxNoteAddRequest):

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
    body: BlackBoxNoteAddRequest,
    idempotency_key: str | Unset = UNSET,
) -> BlackBoxNote | IdempotentReplayNotice:
    """Add a note to a black box entry

     Adds a note (body 1 to 8000 characters; authorKind defaults to Operator). Briefs include the ten
    newest notes. 400 InvalidArgument for an empty or oversized body.

    Args:
        id (str): Black box entry ID (bbx_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (BlackBoxNoteAddRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
