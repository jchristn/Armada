from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.workspace_create_directory_request import WorkspaceCreateDirectoryRequest
from ...models.workspace_operation_result import WorkspaceOperationResult


def _get_kwargs(
    vessel_id: str,
    *,
    body: WorkspaceCreateDirectoryRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/workspace/vessels/{vessel_id}/directory".format(
            vessel_id=quote(str(vessel_id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> WorkspaceOperationResult:
    if response.status_code == 201:
        response_201 = WorkspaceOperationResult.from_dict(response.json())

        return response_201

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    vessel_id: str,
    *,
    client: ArmadaClient,
    body: WorkspaceCreateDirectoryRequest,
) -> WorkspaceOperationResult:
    """Create one workspace directory

     Creates a directory inside the vessel working tree.

    Args:
        vessel_id (str): Vessel ID (vsl_ prefix)
        body (WorkspaceCreateDirectoryRequest):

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
    body: WorkspaceCreateDirectoryRequest,
) -> WorkspaceOperationResult:
    """Create one workspace directory

     Creates a directory inside the vessel working tree.

    Args:
        vessel_id (str): Vessel ID (vsl_ prefix)
        body (WorkspaceCreateDirectoryRequest):

    """

    return await client.call_async(
        _get_kwargs(
            vessel_id=vessel_id,
            body=body,
        ),
        _parse_response,
    )
