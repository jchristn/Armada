from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.agent_task_detail import AgentTaskDetail


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/agent-tasks/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> AgentTaskDetail:
    if response.status_code == 200:
        response_200 = AgentTaskDetail.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> AgentTaskDetail:
    """Get an agent task

     Returns a task with its history, oldest step first, at most 200 steps. A task that stands for a
    voyage is brought up to date with it first.

    Args:
        id (str): Task ID (tsk_ prefix)

    """

    return client.call(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
) -> AgentTaskDetail:
    """Get an agent task

     Returns a task with its history, oldest step first, at most 200 steps. A task that stands for a
    voyage is brought up to date with it first.

    Args:
        id (str): Task ID (tsk_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
