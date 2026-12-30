from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.conversation_question_set import ConversationQuestionSet
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    question_set_id: str,
    *,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/conversations/{id}/questions/{question_set_id}/dismiss".format(
            id=quote(str(id), safe=""),
            question_set_id=quote(str(question_set_id), safe=""),
        ),
    }

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> ConversationQuestionSet | IdempotentReplayNotice:
    if response.status_code == 200:
        response_200 = ConversationQuestionSet.from_dict(response.json())

        return response_200

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    question_set_id: str,
    *,
    client: ArmadaClient,
    idempotency_key: str | Unset = UNSET,
) -> ConversationQuestionSet | IdempotentReplayNotice:
    """Dismiss the questions of a conversation

     Closes an open question set without an answer. No turn starts, and the employee may ask again later.
    Only a signed-in person who may write in the conversation dismisses it. 409 with Data.Code
    QuestionClosed when it no longer waits.

    Args:
        id (str): Conversation ID (ath_ prefix)
        question_set_id (str): Question set ID (cqs_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.

    """

    return client.call(
        _get_kwargs(
            id=id,
            question_set_id=question_set_id,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    question_set_id: str,
    *,
    client: ArmadaClient,
    idempotency_key: str | Unset = UNSET,
) -> ConversationQuestionSet | IdempotentReplayNotice:
    """Dismiss the questions of a conversation

     Closes an open question set without an answer. No turn starts, and the employee may ask again later.
    Only a signed-in person who may write in the conversation dismisses it. 409 with Data.Code
    QuestionClosed when it no longer waits.

    Args:
        id (str): Conversation ID (ath_ prefix)
        question_set_id (str): Question set ID (cqs_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            question_set_id=question_set_id,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
