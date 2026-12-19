from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.agent_task import AgentTask
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/agent-tasks/{id}/cancel".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> AgentTask | IdempotentReplayNotice:
    if response.status_code == 200:
        response_200 = AgentTask.from_dict(response.json())

        return response_200

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    idempotency_key: str | Unset = UNSET,
) -> AgentTask | IdempotentReplayNotice:
    """Cancel an agent task

     Cancels a task that has not ended: the voyage it stands for is cancelled with it, and a question not
    yet read is withdrawn. Whoever asked for the task may cancel it, and so may an administrator of the
    tenant. A task that has ended answers 409. A task an A2A caller made shows Canceled to that caller
    too.

    Args:
        id (str): Task ID (tsk_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.

    """

    return client.call(
        _get_kwargs(
            id=id,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    idempotency_key: str | Unset = UNSET,
) -> AgentTask | IdempotentReplayNotice:
    """Cancel an agent task

     Cancels a task that has not ended: the voyage it stands for is cancelled with it, and a question not
    yet read is withdrawn. Whoever asked for the task may cancel it, and so may an administrator of the
    tenant. A task that has ended answers 409. A task an A2A caller made shows Canceled to that caller
    too.

    Args:
        id (str): Task ID (tsk_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
