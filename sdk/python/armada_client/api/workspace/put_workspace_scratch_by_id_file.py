from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.workspace_save_request import WorkspaceSaveRequest
from ...models.workspace_save_result import WorkspaceSaveResult


def _get_kwargs(
    id: str,
    *,
    body: WorkspaceSaveRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/workspace/scratch/{id}/file".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> WorkspaceSaveResult:
    if response.status_code == 200:
        response_200 = WorkspaceSaveResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: WorkspaceSaveRequest,
) -> WorkspaceSaveResult:
    """Save one file of a scratch workspace

     Creates or replaces a text file. The workspace's owner or an administrator. ExpectedHash makes a
    change by someone else a 409.

    Args:
        id (str): Scratch workspace ID (swk_ prefix)
        body (WorkspaceSaveRequest):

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
    body: WorkspaceSaveRequest,
) -> WorkspaceSaveResult:
    """Save one file of a scratch workspace

     Creates or replaces a text file. The workspace's owner or an administrator. ExpectedHash makes a
    change by someone else a 409.

    Args:
        id (str): Scratch workspace ID (swk_ prefix)
        body (WorkspaceSaveRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
