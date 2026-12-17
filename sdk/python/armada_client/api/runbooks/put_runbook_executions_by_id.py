from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.runbook_execution import RunbookExecution
from ...models.runbook_execution_update_request import RunbookExecutionUpdateRequest


def _get_kwargs(
    id: str,
    *,
    body: RunbookExecutionUpdateRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/runbook-executions/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> RunbookExecution:
    if response.status_code == 200:
        response_200 = RunbookExecution.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: RunbookExecutionUpdateRequest,
) -> RunbookExecution:
    """Update a runbook execution

     Updates step completion, notes, and status for a running or completed runbook execution.

    Args:
        id (str): Runbook execution ID (rbx_ prefix)
        body (RunbookExecutionUpdateRequest):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: RunbookExecutionUpdateRequest,
) -> RunbookExecution:
    """Update a runbook execution

     Updates step completion, notes, and status for a running or completed runbook execution.

    Args:
        id (str): Runbook execution ID (rbx_ prefix)
        body (RunbookExecutionUpdateRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
