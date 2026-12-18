from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.reveal_request import RevealRequest
from ...models.revealed_credential import RevealedCredential


def _get_kwargs(
    id: str,
    *,
    body: RevealRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/credentials/{id}/reveal".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> RevealedCredential:
    if response.status_code == 200:
        response_200 = RevealedCredential.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: RevealRequest,
) -> RevealedCredential:
    """Reveal a token

     Returns the value of a stored token to a tenant administrator in an elevated session, who gives a
    reason. The reveal is recorded and the owner of the token and the tenant's administrators are told.
    A session has no stored copy (NotRevealable). A global administrator's token needs a global
    administrator. An administrator whose account somebody outside the tenant changed waits
    (AccountHeld). Refused through the remote-access Proxy.

    Args:
        id (str): Credential ID (crd_ prefix)
        body (RevealRequest):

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
    body: RevealRequest,
) -> RevealedCredential:
    """Reveal a token

     Returns the value of a stored token to a tenant administrator in an elevated session, who gives a
    reason. The reveal is recorded and the owner of the token and the tenant's administrators are told.
    A session has no stored copy (NotRevealable). A global administrator's token needs a global
    administrator. An administrator whose account somebody outside the tenant changed waits
    (AccountHeld). Refused through the remote-access Proxy.

    Args:
        id (str): Credential ID (crd_ prefix)
        body (RevealRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
