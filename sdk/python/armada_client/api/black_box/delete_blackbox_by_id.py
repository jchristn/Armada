from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.black_box_delete_result import BlackBoxDeleteResult


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "delete",
        "url": "/api/v1/blackbox/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> BlackBoxDeleteResult:
    if response.status_code == 200:
        response_200 = BlackBoxDeleteResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> BlackBoxDeleteResult:
    """Delete a black box entry

     Deletes the entry and its objects, files, links and notes (two-phase: objects first; an entry whose
    store delete fails stays Deleting and is retried by garbage collection, counted in pending). Tenant
    admins and global admins only; 404 BlackBoxNotFound when missing or not visible.

    Args:
        id (str): Black box entry ID (bbx_ prefix)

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
) -> BlackBoxDeleteResult:
    """Delete a black box entry

     Deletes the entry and its objects, files, links and notes (two-phase: objects first; an entry whose
    store delete fails stays Deleting and is retried by garbage collection, counted in pending). Tenant
    admins and global admins only; 404 BlackBoxNotFound when missing or not visible.

    Args:
        id (str): Black box entry ID (bbx_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
