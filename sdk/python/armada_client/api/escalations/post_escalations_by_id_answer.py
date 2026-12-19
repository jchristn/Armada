from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.escalation import Escalation
from ...models.escalation_answer_request import EscalationAnswerRequest
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: EscalationAnswerRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/escalations/{id}/answer".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Escalation | IdempotentReplayNotice:
    if response.status_code == 200:
        response_200 = Escalation.from_dict(response.json())

        return response_200

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: EscalationAnswerRequest,
    idempotency_key: str | Unset = UNSET,
) -> Escalation | IdempotentReplayNotice:
    """Answer an escalation

     Answers with one of its options (Option, its number), with words (Answer) or with both. A signed-in
    person may answer one that a manager still holds; no token answers for a person. A mission that
    waits for it (AwaitingAnswer) starts again with the answer. 409 when it no longer waits.

    Args:
        id (str): Escalation ID (esc_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (EscalationAnswerRequest):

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
    body: EscalationAnswerRequest,
    idempotency_key: str | Unset = UNSET,
) -> Escalation | IdempotentReplayNotice:
    """Answer an escalation

     Answers with one of its options (Option, its number), with words (Answer) or with both. A signed-in
    person may answer one that a manager still holds; no token answers for a person. A mission that
    waits for it (AwaitingAnswer) starts again with the answer. 409 when it no longer waits.

    Args:
        id (str): Escalation ID (esc_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (EscalationAnswerRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
