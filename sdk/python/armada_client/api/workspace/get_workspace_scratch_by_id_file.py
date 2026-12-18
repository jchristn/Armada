from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.workspace_file_response import WorkspaceFileResponse
from ...types import UNSET


def _get_kwargs(
    id: str,
    *,
    path: str,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["path"] = path

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/workspace/scratch/{id}/file".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> WorkspaceFileResponse:
    if response.status_code == 200:
        response_200 = WorkspaceFileResponse.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    path: str,
) -> WorkspaceFileResponse:
    """Read one file of a scratch workspace

     Content and metadata. IsEditable is false for anyone but the owner.

    Args:
        id (str): Scratch workspace ID (swk_ prefix)
        path (str): File inside the workspace

    """

    return client.call(
        _get_kwargs(
            id=id,
            path=path,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    path: str,
) -> WorkspaceFileResponse:
    """Read one file of a scratch workspace

     Content and metadata. IsEditable is false for anyone but the owner.

    Args:
        id (str): Scratch workspace ID (swk_ prefix)
        path (str): File inside the workspace

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            path=path,
        ),
        _parse_response,
    )
