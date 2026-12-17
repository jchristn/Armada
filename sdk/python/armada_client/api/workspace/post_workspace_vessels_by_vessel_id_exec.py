from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.workspace_exec_request import WorkspaceExecRequest
from ...models.workspace_exec_result import WorkspaceExecResult


def _get_kwargs(
    vessel_id: str,
    *,
    body: WorkspaceExecRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/workspace/vessels/{vessel_id}/exec".format(
            vessel_id=quote(str(vessel_id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> WorkspaceExecResult:
    if response.status_code == 200:
        response_200 = WorkspaceExecResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    vessel_id: str,
    *,
    client: ArmadaClient,
    body: WorkspaceExecRequest,
) -> WorkspaceExecResult:
    """Run a command in the vessel workspace

     Executes a shell command in the vessel working tree (the in-browser dock terminal), bounded by a
    timeout. Tenant administrators only.

    Args:
        vessel_id (str): Vessel ID (vsl_ prefix)
        body (WorkspaceExecRequest):

    """

    return client.call(
        _get_kwargs(
            vessel_id=vessel_id,
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    vessel_id: str,
    *,
    client: ArmadaClient,
    body: WorkspaceExecRequest,
) -> WorkspaceExecResult:
    """Run a command in the vessel workspace

     Executes a shell command in the vessel working tree (the in-browser dock terminal), bounded by a
    timeout. Tenant administrators only.

    Args:
        vessel_id (str): Vessel ID (vsl_ prefix)
        body (WorkspaceExecRequest):

    """

    return await client.call_async(
        _get_kwargs(
            vessel_id=vessel_id,
            body=body,
        ),
        _parse_response,
    )
