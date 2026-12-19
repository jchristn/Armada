from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.remote_card_accept_request import RemoteCardAcceptRequest
from ...models.remote_employee import RemoteEmployee


def _get_kwargs(
    id: str,
    *,
    body: RemoteCardAcceptRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/remote-employees/{id}/accept-card".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> RemoteEmployee:
    if response.status_code == 200:
        response_200 = RemoteEmployee.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: RemoteCardAcceptRequest,
) -> RemoteEmployee:
    """Accept a changed Agent Card

     Makes the changed card the one Armada uses, and the employee takes work again. Send PendingCardHash
    as it was read with the changes: a card that changed again since is not accepted. A person's act.

    Args:
        id (str): Employee ID (emp_ prefix) or name
        body (RemoteCardAcceptRequest):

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
    body: RemoteCardAcceptRequest,
) -> RemoteEmployee:
    """Accept a changed Agent Card

     Makes the changed card the one Armada uses, and the employee takes work again. Send PendingCardHash
    as it was read with the changes: a card that changed again since is not accepted. A person's act.

    Args:
        id (str): Employee ID (emp_ prefix) or name
        body (RemoteCardAcceptRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
