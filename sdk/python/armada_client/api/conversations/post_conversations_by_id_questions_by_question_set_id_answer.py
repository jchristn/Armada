from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.conversation_question_answer_request import ConversationQuestionAnswerRequest
from ...models.conversation_question_answer_response import ConversationQuestionAnswerResponse
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    question_set_id: str,
    *,
    body: ConversationQuestionAnswerRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/conversations/{id}/questions/{question_set_id}/answer".format(
            id=quote(str(id), safe=""),
            question_set_id=quote(str(question_set_id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> ConversationQuestionAnswerResponse | IdempotentReplayNotice:
    if response.status_code == 200:
        response_200 = ConversationQuestionAnswerResponse.from_dict(response.json())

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
    body: ConversationQuestionAnswerRequest,
    idempotency_key: str | Unset = UNSET,
) -> ConversationQuestionAnswerResponse | IdempotentReplayNotice:
    """Answer the questions of a conversation

     Answers an open question set (QuestionSet of a Question message): one entry in Answers for each
    question, which names it by number (Question, from 1) and has Choices (option numbers from 1; for
    YesNo 1 is yes and 2 is no), Text, or both. Only MultiChoice takes several choices. The answer
    becomes the person's message in the conversation, with the labels instead of the numbers, and starts
    the next turn, or waits for the one under way. Only a signed-in person who may write in the
    conversation answers. The first answer wins: 409 with Data.Code QuestionClosed when the set was
    answered, dismissed or superseded.

    Args:
        id (str): Conversation ID (ath_ prefix)
        question_set_id (str): Question set ID (cqs_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (ConversationQuestionAnswerRequest):

    """

    return client.call(
        _get_kwargs(
            id=id,
            question_set_id=question_set_id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    question_set_id: str,
    *,
    client: ArmadaClient,
    body: ConversationQuestionAnswerRequest,
    idempotency_key: str | Unset = UNSET,
) -> ConversationQuestionAnswerResponse | IdempotentReplayNotice:
    """Answer the questions of a conversation

     Answers an open question set (QuestionSet of a Question message): one entry in Answers for each
    question, which names it by number (Question, from 1) and has Choices (option numbers from 1; for
    YesNo 1 is yes and 2 is no), Text, or both. Only MultiChoice takes several choices. The answer
    becomes the person's message in the conversation, with the labels instead of the numbers, and starts
    the next turn, or waits for the one under way. Only a signed-in person who may write in the
    conversation answers. The first answer wins: 409 with Data.Code QuestionClosed when the set was
    answered, dismissed or superseded.

    Args:
        id (str): Conversation ID (ath_ prefix)
        question_set_id (str): Question set ID (cqs_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (ConversationQuestionAnswerRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            question_set_id=question_set_id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
