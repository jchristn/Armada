from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.workspace_diff_result import WorkspaceDiffResult
from ...types import UNSET, Unset


def _get_kwargs(
    vessel_id: str,
    *,
    path: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["path"] = path

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/workspace/vessels/{vessel_id}/diff".format(
            vessel_id=quote(str(vessel_id), safe=""),
        ),
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> WorkspaceDiffResult:
    if response.status_code == 200:
        response_200 = WorkspaceDiffResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    vessel_id: str,
    *,
    client: ArmadaClient,
    path: str | Unset = UNSET,
) -> WorkspaceDiffResult:
    """Get a working-tree diff

     Returns a unified git diff of the vessel working tree against HEAD, optionally scoped to one path.

    Args:
        vessel_id (str): Vessel ID (vsl_ prefix)
        path (str | Unset): Optional repository-relative path to scope the diff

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
    path: str | Unset = UNSET,
) -> WorkspaceDiffResult:
    """Get a working-tree diff

     Returns a unified git diff of the vessel working tree against HEAD, optionally scoped to one path.

    Args:
        vessel_id (str): Vessel ID (vsl_ prefix)
        path (str | Unset): Optional repository-relative path to scope the diff

    """

    return await client.call_async(
        _get_kwargs(
            vessel_id=vessel_id,
            path=path,
        ),
        _parse_response,
    )
