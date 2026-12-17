from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.workspace_operation_result import WorkspaceOperationResult
from ...types import UNSET


def _get_kwargs(
    vessel_id: str,
    *,
    path: str,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["path"] = path

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "delete",
        "url": "/api/v1/workspace/vessels/{vessel_id}/entry".format(
            vessel_id=quote(str(vessel_id), safe=""),
        ),
        "params": params,
    }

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
    path: str,
) -> WorkspaceOperationResult:
    """Delete one workspace entry

     Deletes one file or directory inside the vessel working tree.

    Args:
        vessel_id (str): Vessel ID (vsl_ prefix)
        path (str): Repository-relative file or directory path

    """

    return client.call(
        _get_kwargs(
            vessel_id=vessel_id,
            path=path,
        ),
        _parse_response,
    )


async def asyncio(
    vessel_id: str,
    *,
    client: ArmadaClient,
    path: str,
) -> WorkspaceOperationResult:
    """Delete one workspace entry

     Deletes one file or directory inside the vessel working tree.

    Args:
        vessel_id (str): Vessel ID (vsl_ prefix)
        path (str): Repository-relative file or directory path

    """

    return await client.call_async(
        _get_kwargs(
            vessel_id=vessel_id,
            path=path,
        ),
        _parse_response,
    )
