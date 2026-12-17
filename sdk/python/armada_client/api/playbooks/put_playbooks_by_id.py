from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.playbook import Playbook
from ...models.playbook_input import PlaybookInput


def _get_kwargs(
    id: str,
    *,
    body: PlaybookInput,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/playbooks/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Playbook:
    if response.status_code == 200:
        response_200 = Playbook.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: PlaybookInput,
) -> Playbook:
    """Update a playbook

     Updates a tenant-scoped markdown playbook.

    Args:
        id (str): Playbook ID (pbk_ prefix)
        body (PlaybookInput):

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
    body: PlaybookInput,
) -> Playbook:
    """Update a playbook

     Updates a tenant-scoped markdown playbook.

    Args:
        id (str): Playbook ID (pbk_ prefix)
        body (PlaybookInput):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
