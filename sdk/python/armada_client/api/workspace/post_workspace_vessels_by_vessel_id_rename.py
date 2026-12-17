from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.workspace_operation_result import WorkspaceOperationResult
from ...models.workspace_rename_request import WorkspaceRenameRequest


def _get_kwargs(
    vessel_id: str,
    *,
    body: WorkspaceRenameRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/workspace/vessels/{vessel_id}/rename".format(
            vessel_id=quote(str(vessel_id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> WorkspaceOperationResult:
    if response.status_code == 200:
        response_200 = WorkspaceOperationResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    vessel_id: str,
    *,
    client: ArmadaClient,
    body: WorkspaceRenameRequest,
) -> WorkspaceOperationResult:
    """Rename or move one workspace entry

     Renames or moves one file or directory inside the vessel working tree.

    Args:
        vessel_id (str): Vessel ID (vsl_ prefix)
        body (WorkspaceRenameRequest):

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
    body: WorkspaceRenameRequest,
) -> WorkspaceOperationResult:
    """Rename or move one workspace entry

     Renames or moves one file or directory inside the vessel working tree.

    Args:
        vessel_id (str): Vessel ID (vsl_ prefix)
        body (WorkspaceRenameRequest):

    """

    return await client.call_async(
        _get_kwargs(
            vessel_id=vessel_id,
            body=body,
        ),
        _parse_response,
    )
