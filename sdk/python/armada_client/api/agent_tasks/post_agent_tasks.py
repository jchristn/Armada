from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.agent_task import AgentTask
from ...models.agent_task_create_request import AgentTaskCreateRequest
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: AgentTaskCreateRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/agent-tasks",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> AgentTask | IdempotentReplayNotice:
    if response.status_code == 201:
        response_201 = AgentTask.from_dict(response.json())

        return response_201

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: AgentTaskCreateRequest,
    idempotency_key: str | Unset = UNSET,
) -> AgentTask | IdempotentReplayNotice:
    """Ask an employee

     A person asks one employee something, and the question becomes a task. It is how a person sends work
    to a remote employee: Armada sends the text to the agent behind it and keeps the answer, marked as
    text from outside, as the task's result. An employee that runs turns (the Manage duty, or an office)
    answers in its next turn. The call returns at once with the task; read it again, or follow the event
    task.changed, until its state is final. The caller has to see the employee. A remote employee whose
    agent takes no work now (not accepted yet, a changed Agent Card that waits, or unreachable) answers
    409 with Data.Code RemoteUnavailable. An employee's run uses assign_work instead and gets 403 with
    Data.Code PersonOnly.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (AgentTaskCreateRequest):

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
    body: AgentTaskCreateRequest,
    idempotency_key: str | Unset = UNSET,
) -> AgentTask | IdempotentReplayNotice:
    """Ask an employee

     A person asks one employee something, and the question becomes a task. It is how a person sends work
    to a remote employee: Armada sends the text to the agent behind it and keeps the answer, marked as
    text from outside, as the task's result. An employee that runs turns (the Manage duty, or an office)
    answers in its next turn. The call returns at once with the task; read it again, or follow the event
    task.changed, until its state is final. The caller has to see the employee. A remote employee whose
    agent takes no work now (not accepted yet, a changed Agent Card that waits, or unreachable) answers
    409 with Data.Code RemoteUnavailable. An employee's run uses assign_work instead and gets 403 with
    Data.Code PersonOnly.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (AgentTaskCreateRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
