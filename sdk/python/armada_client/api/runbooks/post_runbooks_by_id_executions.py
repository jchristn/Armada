from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.runbook_execution import RunbookExecution
from ...models.runbook_execution_start_request import RunbookExecutionStartRequest
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: RunbookExecutionStartRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/runbooks/{id}/executions".format(
            id=quote(str(id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> RunbookExecution:
    if response.status_code == 201:
        response_201 = RunbookExecution.from_dict(response.json())

        return response_201

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: RunbookExecutionStartRequest | Unset = UNSET,
) -> RunbookExecution:
    """Start a runbook execution

     Starts a runbook execution with optional parameter overrides and related incident or deployment
    links.

    Args:
        id (str): Runbook ID
        body (RunbookExecutionStartRequest | Unset):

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
    body: RunbookExecutionStartRequest | Unset = UNSET,
) -> RunbookExecution:
    """Start a runbook execution

     Starts a runbook execution with optional parameter overrides and related incident or deployment
    links.

    Args:
        id (str): Runbook ID
        body (RunbookExecutionStartRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
