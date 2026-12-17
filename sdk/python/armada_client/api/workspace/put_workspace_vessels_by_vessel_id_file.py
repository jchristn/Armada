from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.workspace_save_request import WorkspaceSaveRequest
from ...models.workspace_save_result import WorkspaceSaveResult


def _get_kwargs(
    vessel_id: str,
    *,
    body: WorkspaceSaveRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/workspace/vessels/{vessel_id}/file".format(
            vessel_id=quote(str(vessel_id), safe=""),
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
    vessel_id: str,
    *,
    client: ArmadaClient,
    body: WorkspaceSaveRequest,
) -> WorkspaceSaveResult:
    """Save one workspace file

     Writes text content into the vessel working tree with optimistic concurrency validation.

    Args:
        vessel_id (str): Vessel ID (vsl_ prefix)
        body (WorkspaceSaveRequest):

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
    body: WorkspaceSaveRequest,
) -> WorkspaceSaveResult:
    """Save one workspace file

     Writes text content into the vessel working tree with optimistic concurrency validation.

    Args:
        vessel_id (str): Vessel ID (vsl_ prefix)
        body (WorkspaceSaveRequest):

    """

    return await client.call_async(
        _get_kwargs(
            vessel_id=vessel_id,
            body=body,
        ),
        _parse_response,
    )
