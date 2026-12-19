from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.scratch_workspace import ScratchWorkspace


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/scratch-workspaces/{id}/clean".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> ScratchWorkspace:
    if response.status_code == 200:
        response_200 = ScratchWorkspace.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> ScratchWorkspace:
    """Clean a scratch workspace

     Deletes the directory now and marks the workspace Cleaned. Its owner or an administrator; 409 while
    its mission runs.

    Args:
        id (str): Scratch workspace ID (swk_ prefix)

    """

    return client.call(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
) -> ScratchWorkspace:
    """Clean a scratch workspace

     Deletes the directory now and marks the workspace Cleaned. Its owner or an administrator; 409 while
    its mission runs.

    Args:
        id (str): Scratch workspace ID (swk_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
